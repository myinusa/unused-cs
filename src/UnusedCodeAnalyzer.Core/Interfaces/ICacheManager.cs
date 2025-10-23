namespace UnusedCodeAnalyzer.Core.Interfaces;

/// <summary>
/// Interface for managing analysis cache.
/// </summary>
public interface ICacheManager
{
    /// <summary>
    /// Gets a cached value by key.
    /// </summary>
    /// <typeparam name="T">The type of value to retrieve.</typeparam>
    /// <param name="key">The cache key.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the operation and contains the cached value or default if not found.</returns>
    Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default) where T : class;

    /// <summary>
    /// Sets a value in the cache with optional expiration.
    /// </summary>
    /// <typeparam name="T">The type of value to cache.</typeparam>
    /// <param name="key">The cache key.</param>
    /// <param name="value">The value to cache.</param>
    /// <param name="expiration">Optional expiration time.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the cache operation.</returns>
    Task SetAsync<T>(string key, T value, TimeSpan? expiration = null, CancellationToken cancellationToken = default) where T : class;

    /// <summary>
    /// Removes a value from the cache.
    /// </summary>
    /// <param name="key">The cache key to remove.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the cache operation.</returns>
    Task RemoveAsync(string key, CancellationToken cancellationToken = default);

    /// <summary>
    /// Checks if a key exists in the cache.
    /// </summary>
    /// <param name="key">The cache key to check.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the operation and contains true if the key exists.</returns>
    Task<bool> ExistsAsync(string key, CancellationToken cancellationToken = default);

    /// <summary>
    /// Clears all values from the cache.
    /// </summary>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the cache operation.</returns>
    Task ClearAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets cache statistics.
    /// </summary>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the operation and contains cache statistics.</returns>
    Task<CacheStatistics> GetStatisticsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Removes expired entries from the cache.
    /// </summary>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the cleanup operation and contains the number of removed entries.</returns>
    Task<int> RemoveExpiredEntriesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Preloads frequently used data into the cache.
    /// </summary>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the preload operation.</returns>
    Task PreloadCommonDataAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets or sets the size limit for the cache.
    /// </summary>
    int MaxSize { get; set; }

    /// <summary>
    /// Gets or sets the default expiration time for cache entries.
    /// </summary>
    TimeSpan DefaultExpiration { get; set; }

    /// <summary>
    /// Gets whether the cache is enabled.
    /// </summary>
    bool IsEnabled { get; set; }
}

/// <summary>
/// Represents cache statistics.
/// </summary>
public class CacheStatistics
{
    /// <summary>
    /// Gets or sets the total number of entries in the cache.
    /// </summary>
    public int TotalEntries { get; set; }

    /// <summary>
    /// Gets or sets the number of cache hits.
    /// </summary>
    public long Hits { get; set; }

    /// <summary>
    /// Gets or sets the number of cache misses.
    /// </summary>
    public long Misses { get; set; }

    /// <summary>
    /// Gets or sets the cache hit ratio (0-1).
    /// </summary>
    public double HitRatio => (Hits + Misses) > 0 ? (double)Hits / (Hits + Misses) : 0;

    /// <summary>
    /// Gets or sets the total memory usage in bytes.
    /// </summary>
    public long MemoryUsageBytes { get; set; }

    /// <summary>
    /// Gets or sets the number of expired entries that have been removed.
    /// </summary>
    public long ExpiredEntriesRemoved { get; set; }

    /// <summary>
    /// Gets or sets the number of entries removed due to size limits.
    /// </summary>
    public long EvictedEntries { get; set; }

    /// <summary>
    /// Gets or sets when the cache was created.
    /// </summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// Gets or sets when the cache statistics were last updated.
    /// </summary>
    public DateTime LastUpdated { get; set; }

    /// <summary>
    /// Gets or sets the average entry size in bytes.
    /// </summary>
    public double AverageEntrySize => TotalEntries > 0 ? (double)MemoryUsageBytes / TotalEntries : 0;

    /// <summary>
    /// Gets or sets the number of reference cache entries.
    /// </summary>
    public int ReferenceCacheEntries { get; set; }

    /// <summary>
    /// Gets or sets the number of symbol cache entries.
    /// </summary>
    public int SymbolCacheEntries { get; set; }

    /// <summary>
    /// Gets or sets the maximum cache size.
    /// </summary>
    public int MaxCacheSize { get; set; }

    /// <summary>
    /// Gets or sets the cache expiration time.
    /// </summary>
    public TimeSpan CacheExpiration { get; set; }

    /// <summary>
    /// Gets or sets the total hit count.
    /// </summary>
    public long HitCount { get; set; }

    /// <summary>
    /// Gets or sets the total miss count.
    /// </summary>
    public long MissCount { get; set; }
}