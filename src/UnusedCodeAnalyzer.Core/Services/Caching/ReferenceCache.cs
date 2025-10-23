using Microsoft.CodeAnalysis;
using Microsoft.Extensions.Logging;
using System.Collections.Concurrent;
using UnusedCodeAnalyzer.Core.Interfaces;
using UnusedCodeAnalyzer.Core.Models.Analysis;
using UnusedCodeAnalyzer.Common.Logging;

namespace UnusedCodeAnalyzer.Core.Services.Caching;

/// <summary>
/// Cache for storing symbol reference information to improve analysis performance.
/// </summary>
public class ReferenceCache : IReferenceCache, IDisposable
{
    private readonly ILogger<ReferenceCache> _logger;
    private readonly ConcurrentDictionary<string, CachedReferenceData> _referenceCache;
    private readonly ConcurrentDictionary<string, CachedSymbolData> _symbolCache;
    private readonly Timer? _cleanupTimer;
    private bool _disposed;

    /// <summary>
    /// Initializes a new instance of the <see cref="ReferenceCache"/> class.
    /// </summary>
    /// <param name="logger">The logger.</param>
    public ReferenceCache(ILogger<ReferenceCache> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _referenceCache = new ConcurrentDictionary<string, CachedReferenceData>();
        _symbolCache = new ConcurrentDictionary<string, CachedSymbolData>();

        // Start cleanup timer
        _cleanupTimer = new Timer(
            PerformCleanup,
            null,
            TimeSpan.FromMinutes(15), // Initial delay
            TimeSpan.FromMinutes(15));  // Interval

        _logger.LogDebug("Reference cache initialized");
    }

    /// <summary>
    /// Gets or sets the maximum cache size.
    /// </summary>
    public int MaxCacheSize { get; set; } = 10000;

    /// <summary>
    /// Gets or sets the cache expiration time.
    /// </summary>
    public TimeSpan CacheExpiration { get; set; } = TimeSpan.FromMinutes(30);

    /// <summary>
    /// Gets reference data for a symbol.
    /// </summary>
    /// <param name="symbol">The symbol to get references for.</param>
    /// <returns>The cached reference data, or null if not found.</returns>
    public CachedReferenceData? GetReferences(ISymbol symbol)
    {
        if (symbol == null)
        {
            return null;
        }

        var key = GetSymbolKey(symbol);

        if (_referenceCache.TryGetValue(key, out var cachedData))
        {
            if (!IsExpired(cachedData))
            {
                _logger.LogDebug("Cache hit for symbol references: {SymbolName}", symbol.Name);
                cachedData.LastAccessed = DateTime.UtcNow;
                return cachedData;
            }
            else
            {
                // Remove expired entry
                _referenceCache.TryRemove(key, out _);
            }
        }

        return null;
    }

    /// <summary>
    /// Stores reference data for a symbol.
    /// </summary>
    /// <param name="symbol">The symbol to store references for.</param>
    /// <param name="references">The reference data to cache.</param>
    public void SetReferences(ISymbol symbol, CachedReferenceData references)
    {
        if (symbol == null || references == null)
        {
            return;
        }

        // Check cache size limit
        if (_referenceCache.Count >= MaxCacheSize)
        {
            EvictLeastRecentlyUsed();
        }

        var key = GetSymbolKey(symbol);
        references.CreatedAt = DateTime.UtcNow;
        references.LastAccessed = DateTime.UtcNow;

        _referenceCache.AddOrUpdate(key, references, (_, _) => references);

        _logger.LogDebug(
            "Cached {ReferenceCount} references for symbol: {SymbolName}",
            references.References?.Count ?? 0,
            symbol.Name);
    }

    /// <summary>
    /// Gets symbol data by key.
    /// </summary>
    /// <param name="symbolKey">The symbol key to look up.</param>
    /// <returns>The cached symbol data, or null if not found.</returns>
    public CachedSymbolData? GetSymbolData(string symbolKey)
    {
        if (string.IsNullOrWhiteSpace(symbolKey))
        {
            return null;
        }

        if (_symbolCache.TryGetValue(symbolKey, out var cachedData))
        {
            if (!IsExpired(cachedData))
            {
                _logger.LogDebug("Cache hit for symbol data: {SymbolKey}", symbolKey);
                cachedData.LastAccessed = DateTime.UtcNow;
                return cachedData;
            }
            else
            {
                // Remove expired entry
                _symbolCache.TryRemove(symbolKey, out _);
            }
        }

        return null;
    }

    /// <summary>
    /// Stores symbol data.
    /// </summary>
    /// <param name="symbolKey">The key for the symbol.</param>
    /// <param name="symbolData">The symbol data to cache.</param>
    public void SetSymbolData(string symbolKey, CachedSymbolData symbolData)
    {
        if (string.IsNullOrWhiteSpace(symbolKey) || symbolData == null)
        {
            return;
        }

        // Check cache size limit
        if (_symbolCache.Count >= MaxCacheSize)
        {
            EvictLeastRecentlyUsedSymbols();
        }

        symbolData.CreatedAt = DateTime.UtcNow;
        symbolData.LastAccessed = DateTime.UtcNow;

        _symbolCache.AddOrUpdate(symbolKey, symbolData, (_, _) => symbolData);

        _logger.LogDebug("Cached symbol data for key: {SymbolKey}", symbolKey);
    }

    /// <summary>
    /// Removes expired entries from the cache.
    /// </summary>
    public void RemoveExpiredEntries()
    {
        var now = DateTime.UtcNow;
        var expiredReferences = new List<string>();
        var expiredSymbols = new List<string>();

        // Check reference cache
        foreach (var kvp in _referenceCache)
        {
            if (IsExpired(kvp.Value, now))
            {
                expiredReferences.Add(kvp.Key);
            }
        }

        // Check symbol cache
        foreach (var kvp in _symbolCache)
        {
            if (IsExpired(kvp.Value, now))
            {
                expiredSymbols.Add(kvp.Key);
            }
        }

        // Remove expired entries
        var removedReferences = 0;
        foreach (var key in expiredReferences)
        {
            if (_referenceCache.TryRemove(key, out _))
            {
                removedReferences++;
            }
        }

        var removedSymbols = 0;
        foreach (var key in expiredSymbols)
        {
            if (_symbolCache.TryRemove(key, out _))
            {
                removedSymbols++;
            }
        }

        if (removedReferences > 0 || removedSymbols > 0)
        {
            _logger.LogDebug(
                "Removed {RemovedReferences} expired reference entries and {RemovedSymbols} expired symbol entries",
                removedReferences,
                removedSymbols);
        }
    }

    /// <summary>
    /// Gets cache statistics.
    /// </summary>
    /// <returns>Cache statistics.</returns>
    public CacheStatistics GetStatistics()
    {
        var referenceCacheSize = _referenceCache.Count;
        var symbolCacheSize = _symbolCache.Count;
        var totalSize = referenceCacheSize + symbolCacheSize;

        return new CacheStatistics
        {
            TotalEntries = totalSize,
            ReferenceCacheEntries = referenceCacheSize,
            SymbolCacheEntries = symbolCacheSize,
            MaxCacheSize = MaxCacheSize,
            CacheExpiration = CacheExpiration,
            HitCount = 0, // TODO: Implement hit counting
            MissCount = 0   // TODO: Implement hit counting
        };
    }

    /// <summary>
    /// Clears all cache entries.
    /// </summary>
    public void Clear()
    {
        _referenceCache.Clear();
        _symbolCache.Clear();
        _logger.LogDebug("Reference cache cleared");
    }

    /// <summary>
    /// Releases unmanaged resources.
    /// </summary>
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// Releases unmanaged and managed resources.
    /// </summary>
    /// <param name="disposing">Whether to dispose managed resources.</param>
    protected virtual void Dispose(bool disposing)
    {
        if (!_disposed && disposing)
        {
            _cleanupTimer?.Dispose();
            Clear();
            _disposed = true;
        }
    }

    /// <summary>
    /// Generates a unique key for a symbol.
    /// </summary>
    /// <param name="symbol">The symbol to generate a key for.</param>
    /// <returns>A unique key for the symbol.</returns>
    private static string GetSymbolKey(ISymbol symbol)
    {
        return symbol.GetDocumentationCommentId() ?? symbol.Name ?? "unknown";
    }

    /// <summary>
    /// Checks if cache data is expired.
    /// </summary>
    /// <param name="cachedData">The cached data to check.</param>
    /// <param name="now">The current time.</param>
    /// <returns>True if the data is expired.</returns>
    private bool IsExpired(CachedDataBase cachedData, DateTime? now = null)
    {
        var currentTime = now ?? DateTime.UtcNow;
        return currentTime - cachedData.CreatedAt > CacheExpiration;
    }

    /// <summary>
    /// Evicts least recently used entries from reference cache.
    /// </summary>
    private void EvictLeastRecentlyUsed()
    {
        var toRemove = (int)(MaxCacheSize * 0.1); // Remove 10%
        var lruEntries = _referenceCache
            .OrderBy(kvp => kvp.Value.LastAccessed)
            .Take(toRemove)
            .Select(kvp => kvp.Key)
            .ToList();

        foreach (var key in lruEntries)
        {
            _referenceCache.TryRemove(key, out _);
        }

        _logger.LogDebug("Evicted {Count} LRU entries from reference cache", lruEntries.Count);
    }

    /// <summary>
    /// Evicts least recently used entries from symbol cache.
    /// </summary>
    private void EvictLeastRecentlyUsedSymbols()
    {
        var toRemove = (int)(MaxCacheSize * 0.1); // Remove 10%
        var lruEntries = _symbolCache
            .OrderBy(kvp => kvp.Value.LastAccessed)
            .Take(toRemove)
            .Select(kvp => kvp.Key)
            .ToList();

        foreach (var key in lruEntries)
        {
            _symbolCache.TryRemove(key, out _);
        }

        _logger.LogDebug("Evicted {Count} LRU entries from symbol cache", lruEntries.Count);
    }

    /// <summary>
    /// Performs periodic cleanup of expired entries.
    /// </summary>
    /// <param name="state">Timer state (unused).</param>
    private void PerformCleanup(object? state)
    {
        try
        {
            RemoveExpiredEntries();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error during cache cleanup");
        }
    }
}

/// <summary>
/// Interface for reference caching operations.
/// </summary>
public interface IReferenceCache : IDisposable
{
    /// <summary>
    /// Gets reference data for a symbol.
    /// </summary>
    /// <param name="symbol">The symbol to get references for.</param>
    /// <returns>The cached reference data, or null if not found.</returns>
    CachedReferenceData? GetReferences(ISymbol symbol);

    /// <summary>
    /// Stores reference data for a symbol.
    /// </summary>
    /// <param name="symbol">The symbol to store references for.</param>
    /// <param name="references">The reference data to cache.</param>
    void SetReferences(ISymbol symbol, CachedReferenceData references);

    /// <summary>
    /// Gets symbol data by key.
    /// </summary>
    /// <param name="symbolKey">The symbol key to look up.</param>
    /// <returns>The cached symbol data, or null if not found.</returns>
    CachedSymbolData? GetSymbolData(string symbolKey);

    /// <summary>
    /// Stores symbol data.
    /// </summary>
    /// <param name="symbolKey">The key for the symbol.</param>
    /// <param name="symbolData">The symbol data to cache.</param>
    void SetSymbolData(string symbolKey, CachedSymbolData symbolData);

    /// <summary>
    /// Removes expired entries from the cache.
    /// </summary>
    void RemoveExpiredEntries();

    /// <summary>
    /// Gets cache statistics.
    /// </summary>
    /// <returns>Cache statistics.</returns>
    CacheStatistics GetStatistics();

    /// <summary>
    /// Clears all cache entries.
    /// </summary>
    void Clear();

    /// <summary>
    /// Gets or sets the maximum cache size.
    /// </summary>
    int MaxCacheSize { get; set; }

    /// <summary>
    /// Gets or sets the cache expiration time.
    /// </summary>
    TimeSpan CacheExpiration { get; set; }
}

/// <summary>
/// Base class for cached data.
/// </summary>
public abstract class CachedDataBase
{
    /// <summary>
    /// Gets or sets when the data was created.
    /// </summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// Gets or sets when the data was last accessed.
    /// </summary>
    public DateTime LastAccessed { get; set; }
}

/// <summary>
/// Cached reference data for a symbol.
/// </summary>
public class CachedReferenceData : CachedDataBase
{
    /// <summary>
    /// Gets or sets the collection of reference locations.
    /// </summary>
    public List<ReferenceLocation>? References { get; set; }

    /// <summary>
    /// Gets or sets whether the symbol has any references.
    /// </summary>
    public bool HasReferences { get; set; }

    /// <summary>
    /// Gets or sets metadata about the reference data.
    /// </summary>
    public Dictionary<string, object> Metadata { get; set; } = new();
}

/// <summary>
/// Cached symbol data.
/// </summary>
public class CachedSymbolData : CachedDataBase
{
    /// <summary>
    /// Gets or sets the symbol kind.
    /// </summary>
    public Core.Models.Enums.SymbolKind Kind { get; set; }

    /// <summary>
    /// Gets or sets the symbol accessibility.
    /// </summary>
    public Core.Models.Enums.Accessibility Accessibility { get; set; }

    /// <summary>
    /// Gets or sets the fully qualified name.
    /// </summary>
    public string FullyQualifiedName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the containing type.
    /// </summary>
    public string? ContainingType { get; set; }

    /// <summary>
    /// Gets or sets metadata about the symbol.
    /// </summary>
    public Dictionary<string, object> Metadata { get; set; } = new();
}