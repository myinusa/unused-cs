namespace UnusedCodeAnalyzer.Core.Models.Configuration;

/// <summary>
/// Represents configuration for performance optimization.
/// </summary>
public class PerformanceConfiguration
{
    /// <summary>
    /// Gets or sets the maximum degree of parallelism.
    /// </summary>
    public int MaxDegreeOfParallelism { get; set; } = Environment.ProcessorCount;

    /// <summary>
    /// Gets or sets the memory usage threshold in MB.
    /// </summary>
    public long MemoryThresholdMb { get; set; } = 1024; // 1GB

    /// <summary>
    /// Gets or sets whether to enable caching.
    /// </summary>
    public bool EnableCaching { get; set; } = true;

    /// <summary>
    /// Gets or sets the maximum cache size in entries.
    /// </summary>
    public int MaxCacheSize { get; set; } = 10000;

    /// <summary>
    /// Gets or sets the cache expiration time in minutes.
    /// </summary>
    public int CacheExpirationMinutes { get; set; } = 30;

    /// <summary>
    /// Gets or sets the batch size for processing files.
    /// </summary>
    public int BatchSize { get; set; } = 100;

    /// <summary>
    /// Gets or sets whether to use incremental analysis.
    /// </summary>
    public bool UseIncrementalAnalysis { get; set; } = false;

    /// <summary>
    /// Gets or sets whether to load projects lazily.
    /// </summary>
    public bool LazyProjectLoading { get; set; } = true;

    /// <summary>
    /// Gets or sets whether to use streaming for large files.
    /// </summary>
    public bool UseStreamingForLargeFiles { get; set; } = true;

    /// <summary>
    /// Gets or sets the timeout for analysis operations in seconds.
    /// </summary>
    public int AnalysisTimeoutSeconds { get; set; } = 300; // 5 minutes

    /// <summary>
    /// Gets or sets the maximum number of concurrent file operations.
    /// </summary>
    public int MaxConcurrentFileOperations { get; set; } = 50;

    /// <summary>
    /// Gets or sets whether to enable memory monitoring.
    /// </summary>
    public bool EnableMemoryMonitoring { get; set; } = true;

    /// <summary>
    /// Gets or sets whether to enable performance profiling.
    /// </summary>
    public bool EnableProfiling { get; set; } = false;

    /// <summary>
    /// Gets or sets whether to enable parallel processing.
    /// </summary>
    public bool EnableParallelProcessing { get; set; } = true;

    /// <summary>
    /// Gets or sets the maximum memory usage in MB.
    /// </summary>
    public int MaxMemoryUsageMB { get; set; } = 2048; // 2GB

    /// <summary>
    /// Gets or sets whether to enable incremental analysis.
    /// </summary>
    public bool EnableIncrementalAnalysis { get; set; } = false;

    /// <summary>
    /// Validates the performance configuration according to data model rules.
    /// </summary>
    /// <returns>A list of validation errors, empty if valid.</returns>
    public List<string> Validate()
    {
        var errors = new List<string>();

        // MaxDegreeOfParallelism must be positive
        if (MaxDegreeOfParallelism <= 0)
        {
            errors.Add("MaxDegreeOfParallelism must be positive");
        }

        // MaxDegreeOfParallelism should be reasonable
        if (MaxDegreeOfParallelism > Environment.ProcessorCount * 2)
        {
            errors.Add($"MaxDegreeOfParallelism should not exceed {Environment.ProcessorCount * 2} (2x processor count)");
        }

        // MemoryThresholdMb must be positive
        if (MemoryThresholdMb <= 0)
        {
            errors.Add("MemoryThresholdMb must be positive");
        }

        // MemoryThresholdMb should be reasonable
        if (MemoryThresholdMb > 16384) // 16GB
        {
            errors.Add("MemoryThresholdMb should not exceed 16GB for practical reasons");
        }

        // MaxCacheSize must be positive
        if (MaxCacheSize <= 0)
        {
            errors.Add("MaxCacheSize must be positive");
        }

        // CacheExpirationMinutes must be positive
        if (CacheExpirationMinutes <= 0)
        {
            errors.Add("CacheExpirationMinutes must be positive");
        }

        // BatchSize must be positive
        if (BatchSize <= 0)
        {
            errors.Add("BatchSize must be positive");
        }

        // BatchSize should be reasonable
        if (BatchSize > 1000)
        {
            errors.Add("BatchSize should not exceed 1000 for performance reasons");
        }

        // AnalysisTimeoutSeconds must be positive
        if (AnalysisTimeoutSeconds <= 0)
        {
            errors.Add("AnalysisTimeoutSeconds must be positive");
        }

        // AnalysisTimeoutSeconds should be reasonable
        if (AnalysisTimeoutSeconds > 3600) // 1 hour
        {
            errors.Add("AnalysisTimeoutSeconds should not exceed 1 hour (3600 seconds)");
        }

        // MaxConcurrentFileOperations must be positive
        if (MaxConcurrentFileOperations <= 0)
        {
            errors.Add("MaxConcurrentFileOperations must be positive");
        }

        // MaxConcurrentFileOperations should be reasonable
        if (MaxConcurrentFileOperations > 1000)
        {
            errors.Add("MaxConcurrentFileOperations should not exceed 1000");
        }

        // Logical consistency
        if (EnableCaching && MaxCacheSize < 100)
        {
            errors.Add("MaxCacheSize should be at least 100 when caching is enabled");
        }

        return errors;
    }

    /// <summary>
    /// Gets whether the performance configuration is valid.
    /// </summary>
    public bool IsValid => !Validate().Any();

    /// <summary>
    /// Gets the memory threshold in bytes.
    /// </summary>
    public long MemoryThresholdBytes => MemoryThresholdMb * 1024 * 1024;

    /// <summary>
    /// Gets the cache expiration as a TimeSpan.
    /// </summary>
    public TimeSpan CacheExpiration => TimeSpan.FromMinutes(CacheExpirationMinutes);

    /// <summary>
    /// Gets the analysis timeout as a TimeSpan.
    /// </summary>
    public TimeSpan AnalysisTimeout => TimeSpan.FromSeconds(AnalysisTimeoutSeconds);

    /// <summary>
    /// Creates a default performance configuration.
    /// </summary>
    public static PerformanceConfiguration Default => new()
    {
        MaxDegreeOfParallelism = Environment.ProcessorCount,
        MemoryThresholdMb = 1024, // 1GB
        EnableCaching = true,
        MaxCacheSize = 10000,
        CacheExpirationMinutes = 30,
        BatchSize = 100,
        UseIncrementalAnalysis = false,
        LazyProjectLoading = true,
        UseStreamingForLargeFiles = true,
        AnalysisTimeoutSeconds = 300, // 5 minutes
        MaxConcurrentFileOperations = 50,
        EnableMemoryMonitoring = true,
        EnableProfiling = false
    };
}