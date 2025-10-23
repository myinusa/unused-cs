namespace UnusedCodeAnalyzer.Core.Models.Analysis;

/// <summary>
/// Represents performance metrics collected during analysis.
/// </summary>
public class PerformanceMetrics
{
    /// <summary>
    /// Gets or sets the peak memory usage in bytes.
    /// </summary>
    public long PeakMemoryUsage { get; set; }

    /// <summary>
    /// Gets or sets the average memory usage in bytes.
    /// </summary>
    public long AverageMemoryUsage { get; set; }

    /// <summary>
    /// Gets or sets the peak CPU usage percentage.
    /// </summary>
    public double PeakCpuUsage { get; set; }

    /// <summary>
    /// Gets or sets the average CPU usage percentage.
    /// </summary>
    public double AverageCpuUsage { get; set; }

    /// <summary>
    /// Gets or sets the number of symbols processed per second.
    /// </summary>
    public double SymbolsPerSecond { get; set; }

    /// <summary>
    /// Gets or sets the number of files processed per second.
    /// </summary>
    public double FilesPerSecond { get; set; }

    /// <summary>
    /// Gets or sets the cache hit ratio (0-1).
    /// </summary>
    public double CacheHitRatio { get; set; }

    /// <summary>
    /// Gets or sets the total number of cache hits.
    /// </summary>
    public long CacheHits { get; set; }

    /// <summary>
    /// Gets or sets the total number of cache misses.
    /// </summary>
    public long CacheMisses { get; set; }

    /// <summary>
    /// Gets or sets the duration of initialization phase.
    /// </summary>
    public TimeSpan InitializationTime { get; set; }

    /// <summary>
    /// Gets or sets the duration of symbol discovery phase.
    /// </summary>
    public TimeSpan SymbolDiscoveryTime { get; set; }

    /// <summary>
    /// Gets or sets the duration of reference analysis phase.
    /// </summary>
    public TimeSpan ReferenceAnalysisTime { get; set; }

    /// <summary>
    /// Gets or sets the duration of reporting phase.
    /// </summary>
    public TimeSpan ReportingTime { get; set; }

    /// <summary>
    /// Validates the performance metrics.
    /// </summary>
    /// <returns>A list of validation errors, empty if valid.</returns>
    public List<string> Validate()
    {
        var errors = new List<string>();

        // Memory usage should be positive
        if (PeakMemoryUsage < 0)
        {
            errors.Add($"PeakMemoryUsage must be non-negative: {PeakMemoryUsage}");
        }

        if (AverageMemoryUsage < 0)
        {
            errors.Add($"AverageMemoryUsage must be non-negative: {AverageMemoryUsage}");
        }

        if (PeakMemoryUsage > 0 && AverageMemoryUsage > 0 && AverageMemoryUsage > PeakMemoryUsage)
        {
            errors.Add("AverageMemoryUsage cannot be greater than PeakMemoryUsage");
        }

        // CPU usage should be in valid range (0-100)
        if (PeakCpuUsage < 0 || PeakCpuUsage > 100)
        {
            errors.Add($"PeakCpuUsage must be between 0 and 100: {PeakCpuUsage}");
        }

        if (AverageCpuUsage < 0 || AverageCpuUsage > 100)
        {
            errors.Add($"AverageCpuUsage must be between 0 and 100: {AverageCpuUsage}");
        }

        if (AverageCpuUsage > 0 && PeakCpuUsage > 0 && AverageCpuUsage > PeakCpuUsage)
        {
            errors.Add("AverageCpuUsage cannot be greater than PeakCpuUsage");
        }

        // Processing rates should be non-negative
        if (SymbolsPerSecond < 0)
        {
            errors.Add($"SymbolsPerSecond must be non-negative: {SymbolsPerSecond}");
        }

        if (FilesPerSecond < 0)
        {
            errors.Add($"FilesPerSecond must be non-negative: {FilesPerSecond}");
        }

        // Cache metrics should be valid
        if (CacheHitRatio < 0 || CacheHitRatio > 1)
        {
            errors.Add($"CacheHitRatio must be between 0 and 1: {CacheHitRatio}");
        }

        if (CacheHits < 0)
        {
            errors.Add($"CacheHits must be non-negative: {CacheHits}");
        }

        if (CacheMisses < 0)
        {
            errors.Add($"CacheMisses must be non-negative: {CacheMisses}");
        }

        // Validate cache hit ratio consistency
        if ((CacheHits + CacheMisses) > 0)
        {
            var calculatedRatio = (double)CacheHits / (CacheHits + CacheMisses);
            var tolerance = 0.01; // 1% tolerance
            if (Math.Abs(CacheHitRatio - calculatedRatio) > tolerance)
            {
                errors.Add($"CacheHitRatio ({CacheHitRatio:F3}) is inconsistent with CacheHits ({CacheHits}) and CacheMisses ({CacheMisses})");
            }
        }
        else if (CacheHitRatio > 0)
        {
            errors.Add("CacheHitRatio should be 0 when there are no cache operations");
        }

        // Time spans should be non-negative
        if (InitializationTime < TimeSpan.Zero)
        {
            errors.Add($"InitializationTime must be non-negative: {InitializationTime}");
        }

        if (SymbolDiscoveryTime < TimeSpan.Zero)
        {
            errors.Add($"SymbolDiscoveryTime must be non-negative: {SymbolDiscoveryTime}");
        }

        if (ReferenceAnalysisTime < TimeSpan.Zero)
        {
            errors.Add($"ReferenceAnalysisTime must be non-negative: {ReferenceAnalysisTime}");
        }

        if (ReportingTime < TimeSpan.Zero)
        {
            errors.Add($"ReportingTime must be non-negative: {ReportingTime}");
        }

        return errors;
    }

    /// <summary>
    /// Gets whether the performance metrics are valid.
    /// </summary>
    public bool IsValid => !Validate().Any();

    /// <summary>
    /// Gets the total cache operations.
    /// </summary>
    public long TotalCacheOperations => CacheHits + CacheMisses;

    /// <summary>
    /// Gets the total analysis time (excluding initialization).
    /// </summary>
    public TimeSpan TotalAnalysisTime => SymbolDiscoveryTime + ReferenceAnalysisTime + ReportingTime;
}