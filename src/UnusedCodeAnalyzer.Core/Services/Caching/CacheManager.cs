using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using System.Collections.Concurrent;
using System.Text.Json;
using UnusedCodeAnalyzer.Core.Interfaces;
using UnusedCodeAnalyzer.Common.Logging;

namespace UnusedCodeAnalyzer.Core.Services.Caching;

/// <summary>
/// Advanced cache manager implementing multi-level caching strategy for performance optimization.
/// Implements T113 - Advanced caching system from research.md#4 caching strategy.
/// </summary>
public class CacheManager : ICacheManager, IDisposable
{
    private readonly ILogger<CacheManager> _logger;
    private readonly IMemoryCache _memoryCache;
    private readonly ConcurrentDictionary<string, CacheEntry> _persistentCache;
    private readonly string _cacheDirectory;
    private readonly Timer? _cleanupTimer;
    private readonly SemaphoreSlim _semaphore;
    private bool _disposed;

    // Cache statistics tracking
    private long _hits;
    private long _misses;
    private long _expiredEntriesRemoved;
    private long _evictedEntries;

    /// <summary>
    /// Initializes a new instance of the <see cref="CacheManager"/> class.
    /// </summary>
    /// <param name="logger">The logger.</param>
    /// <param name="memoryCache">The memory cache instance.</param>
    public CacheManager(ILogger<CacheManager> logger, IMemoryCache memoryCache)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _memoryCache = memoryCache ?? throw new ArgumentNullException(nameof(memoryCache));
        _persistentCache = new ConcurrentDictionary<string, CacheEntry>();
        _semaphore = new SemaphoreSlim(1, 1);

        // Create cache directory for persistent storage
        _cacheDirectory = Path.Combine(Path.GetTempPath(), "UnusedCodeAnalyzer", "Cache");
        Directory.CreateDirectory(_cacheDirectory);

        // Load existing persistent cache
        _ = Task.Run(LoadPersistentCacheAsync);

        // Start cleanup timer
        _cleanupTimer = new Timer(
            PerformCleanup,
            null,
            TimeSpan.FromMinutes(15), // Initial delay
            TimeSpan.FromMinutes(15));  // Interval

        _logger.LogDebug("Cache manager initialized with cache directory: {CacheDirectory}", _cacheDirectory);
    }

    /// <inheritdoc />
    public int MaxSize { get; set; } = 10000;

    /// <inheritdoc />
    public TimeSpan DefaultExpiration { get; set; } = TimeSpan.FromMinutes(30);

    /// <inheritdoc />
    public bool IsEnabled { get; set; } = true;

    /// <inheritdoc />
    public async Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default) where T : class
    {
        if (!IsEnabled)
        {
            _logger.LogTrace("Cache is disabled, returning default for key: {Key}", key);
            Interlocked.Increment(ref _misses);
            return null;
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(key);

        try
        {
            // First try memory cache (fastest)
            if (_memoryCache.TryGetValue(key, out T? memoryValue))
            {
                Interlocked.Increment(ref _hits);
                _logger.LogTrace("Cache hit (memory) for key: {Key}", key);
                return memoryValue;
            }

            // Then try persistent cache
            if (_persistentCache.TryGetValue(key, out var persistentEntry))
            {
                if (persistentEntry.ExpiresAt > DateTime.UtcNow)
                {
                    var deserializedValue = JsonSerializer.Deserialize<T>(persistentEntry.SerializedValue);
                    if (deserializedValue != null)
                    {
                        // Promote to memory cache for faster access next time
                        _memoryCache.Set(key, deserializedValue, TimeSpan.FromMinutes(15));
                        Interlocked.Increment(ref _hits);
                        _logger.LogTrace("Cache hit (persistent) for key: {Key}", key);
                        return deserializedValue;
                    }
                }
                else
                {
                    // Remove expired entry
                    _persistentCache.TryRemove(key, out _);
                    Interlocked.Increment(ref _expiredEntriesRemoved);
                    _logger.LogTrace("Removed expired entry for key: {Key}", key);
                }
            }

            Interlocked.Increment(ref _misses);
            _logger.LogTrace("Cache miss for key: {Key}", key);
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error retrieving cache value for key: {Key}", key);
            Interlocked.Increment(ref _misses);
            return null;
        }
    }

    /// <inheritdoc />
    public async Task SetAsync<T>(string key, T value, TimeSpan? expiration = null, CancellationToken cancellationToken = default) where T : class
    {
        if (!IsEnabled)
        {
            _logger.LogTrace("Cache is disabled, not setting value for key: {Key}", key);
            return;
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ArgumentNullException.ThrowIfNull(value);

        var exp = expiration ?? DefaultExpiration;

        try
        {
            // Set in memory cache with shorter expiration for memory efficiency
            var memoryExpiration = TimeSpan.FromMinutes(Math.Min(exp.TotalMinutes, 15));
            _memoryCache.Set(key, value, memoryExpiration);

            // Set in persistent cache
            var serializedValue = JsonSerializer.Serialize(value);
            var cacheEntry = new CacheEntry
            {
                SerializedValue = serializedValue,
                CreatedAt = DateTime.UtcNow,
                ExpiresAt = DateTime.UtcNow.Add(exp),
                Size = serializedValue.Length,
                Type = typeof(T).Name
            };

            _persistentCache.AddOrUpdate(key, cacheEntry, (_, _) => cacheEntry);

            // Check if we need to enforce size limits
            await EnforceSizeLimitsAsync(cancellationToken);

            _logger.LogTrace("Cache set for key: {Key}, expires in: {Expiration} minutes", key, exp.TotalMinutes);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error setting cache value for key: {Key}", key);
        }
    }

    /// <inheritdoc />
    public async Task RemoveAsync(string key, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);

        try
        {
            _memoryCache.Remove(key);
            _persistentCache.TryRemove(key, out _);

            // Remove from persistent storage
            var filePath = GetCacheFilePath(key);
            if (File.Exists(filePath))
            {
                File.Delete(filePath);
            }

            _logger.LogTrace("Cache entry removed for key: {Key}", key);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error removing cache entry for key: {Key}", key);
        }
    }

    /// <inheritdoc />
    public async Task<bool> ExistsAsync(string key, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);

        try
        {
            // Check memory cache first
            if (_memoryCache.TryGetValue(key, out _))
            {
                return true;
            }

            // Check persistent cache
            if (_persistentCache.TryGetValue(key, out var entry))
            {
                return entry.ExpiresAt > DateTime.UtcNow;
            }

            return false;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error checking cache existence for key: {Key}", key);
            return false;
        }
    }

    /// <inheritdoc />
    public async Task ClearAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await _semaphore.WaitAsync(cancellationToken);

            // Clear memory cache
            if (_memoryCache is MemoryCache memoryCache)
            {
                memoryCache.Compact(1.0);
            }

            // Clear persistent cache
            _persistentCache.Clear();

            // Clear persistent storage
            if (Directory.Exists(_cacheDirectory))
            {
                var files = Directory.GetFiles(_cacheDirectory, "*.cache");
                foreach (var file in files)
                {
                    try
                    {
                        File.Delete(file);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Error deleting cache file: {File}", file);
                    }
                }
            }

            // Reset statistics
            Interlocked.Exchange(ref _hits, 0);
            Interlocked.Exchange(ref _misses, 0);
            Interlocked.Exchange(ref _expiredEntriesRemoved, 0);
            Interlocked.Exchange(ref _evictedEntries, 0);

            _logger.LogInformation("Cache cleared");
        }
        finally
        {
            _semaphore.Release();
        }
    }

    /// <inheritdoc />
    public async Task<CacheStatistics> GetStatisticsAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var totalEntries = _persistentCache.Count;
            var memoryUsageBytes = CalculateMemoryUsage();

            return new CacheStatistics
            {
                TotalEntries = totalEntries,
                Hits = Interlocked.Read(ref _hits),
                Misses = Interlocked.Read(ref _misses),
                MemoryUsageBytes = memoryUsageBytes,
                ExpiredEntriesRemoved = Interlocked.Read(ref _expiredEntriesRemoved),
                EvictedEntries = Interlocked.Read(ref _evictedEntries),
                CreatedAt = DateTime.UtcNow, // We'll use current time as we don't track creation
                LastUpdated = DateTime.UtcNow,
                MaxCacheSize = MaxSize,
                CacheExpiration = DefaultExpiration,
                ReferenceCacheEntries = totalEntries,
                SymbolCacheEntries = 0, // These would be tracked separately if needed
                HitCount = Interlocked.Read(ref _hits),
                MissCount = Interlocked.Read(ref _misses)
            };
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error getting cache statistics");
            return new CacheStatistics
            {
                CreatedAt = DateTime.UtcNow,
                LastUpdated = DateTime.UtcNow,
                MaxCacheSize = MaxSize,
                CacheExpiration = DefaultExpiration
            };
        }
    }

    /// <inheritdoc />
    public async Task<int> RemoveExpiredEntriesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var now = DateTime.UtcNow;
            var expiredKeys = new List<string>();

            foreach (var kvp in _persistentCache)
            {
                if (kvp.Value.ExpiresAt <= now)
                {
                    expiredKeys.Add(kvp.Key);
                }
            }

            foreach (var key in expiredKeys)
            {
                _persistentCache.TryRemove(key, out _);
                _memoryCache.Remove(key);

                var filePath = GetCacheFilePath(key);
                if (File.Exists(filePath))
                {
                    File.Delete(filePath);
                }
            }

            Interlocked.Add(ref _expiredEntriesRemoved, expiredKeys.Count);
            _logger.LogInformation("Removed {Count} expired cache entries", expiredKeys.Count);

            return expiredKeys.Count;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error removing expired cache entries");
            return 0;
        }
    }

    /// <inheritdoc />
    public async Task PreloadCommonDataAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogDebug("Preloading common cache data");

            // Preload commonly accessed patterns and configurations
            var commonPatterns = new[]
            {
                "common_symbols",
                "framework_types",
                "system_attributes",
                "common_namespaces"
            };

            foreach (var pattern in commonPatterns)
            {
                var cached = await GetAsync<object>(pattern, cancellationToken);
                if (cached == null)
                {
                    // In a real implementation, we would load actual common data here
                    // For now, we'll just ensure the cache entries exist
                    await SetAsync(pattern, new { Preloaded = true, Timestamp = DateTime.UtcNow },
                        TimeSpan.FromHours(1), cancellationToken);
                }
            }

            _logger.LogInformation("Common cache data preloaded");
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error preloading common cache data");
        }
    }

    private async Task EnforceSizeLimitsAsync(CancellationToken cancellationToken)
    {
        if (_persistentCache.Count <= MaxSize)
            return;

        try
        {
            await _semaphore.WaitAsync(cancellationToken);

            var entriesToRemove = _persistentCache.Count - MaxSize + 100; // Remove extra to avoid frequent cleanup
            var sortedEntries = _persistentCache
                .OrderBy(kvp => kvp.Value.CreatedAt)
                .Take(entriesToRemove)
                .Select(kvp => kvp.Key)
                .ToList();

            foreach (var key in sortedEntries)
            {
                _persistentCache.TryRemove(key, out _);
                _memoryCache.Remove(key);

                var filePath = GetCacheFilePath(key);
                if (File.Exists(filePath))
                {
                    File.Delete(filePath);
                }
            }

            Interlocked.Add(ref _evictedEntries, entriesToRemove);
            _logger.LogInformation("Evicted {Count} cache entries due to size limits", entriesToRemove);
        }
        finally
        {
            _semaphore.Release();
        }
    }

    private async Task LoadPersistentCacheAsync()
    {
        try
        {
            if (!Directory.Exists(_cacheDirectory))
                return;

            var files = Directory.GetFiles(_cacheDirectory, "*.cache");
            var loadedCount = 0;
            var now = DateTime.UtcNow;

            foreach (var file in files)
            {
                try
                {
                    var key = Path.GetFileNameWithoutExtension(file);
                    var content = await File.ReadAllTextAsync(file);
                    var entry = JsonSerializer.Deserialize<CacheEntry>(content);

                    if (entry != null && entry.ExpiresAt > now)
                    {
                        _persistentCache.TryAdd(key, entry);
                        loadedCount++;
                    }
                    else
                    {
                        // Remove expired file
                        File.Delete(file);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Error loading cache file: {File}", file);
                }
            }

            _logger.LogInformation("Loaded {Count} entries from persistent cache", loadedCount);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error loading persistent cache");
        }
    }

    private async Task SaveToPersistentStorageAsync(string key, CacheEntry entry)
    {
        try
        {
            var filePath = GetCacheFilePath(key);
            var content = JsonSerializer.Serialize(entry);
            await File.WriteAllTextAsync(filePath, content);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error saving cache entry to persistent storage: {Key}", key);
        }
    }

    private string GetCacheFilePath(string key)
    {
        var safeKey = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(key))
            .Replace('/', '_')
            .Replace('+', '-');
        return Path.Combine(_cacheDirectory, $"{safeKey}.cache");
    }

    private long CalculateMemoryUsage()
    {
        return _persistentCache.Values.Sum(entry => entry.Size);
    }

    private void PerformCleanup(object? state)
    {
        try
        {
            _ = Task.Run(async () =>
            {
                await RemoveExpiredEntriesAsync();
                await SavePersistentCacheAsync();
            });
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error during cache cleanup");
        }
    }

    private async Task SavePersistentCacheAsync()
    {
        try
        {
            var tasks = _persistentCache.Select(async kvp =>
            {
                var filePath = GetCacheFilePath(kvp.Key);
                if (!File.Exists(filePath))
                {
                    await SaveToPersistentStorageAsync(kvp.Key, kvp.Value);
                }
            });

            await Task.WhenAll(tasks);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error saving persistent cache");
        }
    }

    /// <summary>
    /// Disposes the cache manager.
    /// </summary>
    public void Dispose()
    {
        if (_disposed)
            return;

        try
        {
            _cleanupTimer?.Dispose();
            _semaphore?.Dispose();
            _ = Task.Run(SavePersistentCacheAsync);
            _logger.LogInformation("Cache manager disposed");
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error disposing cache manager");
        }

        _disposed = true;
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// Represents a cache entry with metadata.
    /// </summary>
    private class CacheEntry
    {
        public string SerializedValue { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime ExpiresAt { get; set; }
        public int Size { get; set; }
        public string Type { get; set; } = string.Empty;
    }
}