namespace UnusedCodeAnalyzer.Core.Interfaces;

/// <summary>
/// Interface for monitoring performance during analysis.
/// </summary>
public interface IPerformanceMonitor
{
    /// <summary>
    /// Starts monitoring a performance operation.
    /// </summary>
    /// <param name="operationName">The name of the operation being monitored.</param>
    /// <param name="metadata">Optional metadata about the operation.</param>
    /// <returns>A disposable that stops monitoring when disposed.</returns>
    IDisposable StartOperation(string operationName, IDictionary<string, object>? metadata = null);

    /// <summary>
    /// Records a performance metric.
    /// </summary>
    /// <param name="metricName">The name of the metric.</param>
    /// <param name="value">The metric value.</param>
    /// <param name="unit">The unit of measurement.</param>
    /// <param name="metadata">Optional metadata about the metric.</param>
    void RecordMetric(string metricName, double value, string unit = "", IDictionary<string, object>? metadata = null);

    /// <summary>
    /// Records a performance counter.
    /// </summary>
    /// <param name="counterName">The name of the counter.</param>
    /// <param name="increment">The amount to increment the counter by (default: 1).</param>
    /// <param name="metadata">Optional metadata about the counter.</param>
    void RecordCounter(string counterName, long increment = 1, IDictionary<string, object>? metadata = null);

    /// <summary>
    /// Records memory usage at a point in time.
    /// </summary>
    /// <param name="context">The context in which memory is being measured.</param>
    void RecordMemoryUsage(string context);

    /// <summary>
    /// Gets current performance metrics.
    /// </summary>
    /// <returns>A collection of current performance metrics.</returns>
    IEnumerable<PerformanceMetric> GetCurrentMetrics();

    /// <summary>
    /// Gets performance metrics for a specific operation.
    /// </summary>
    /// <param name="operationName">The name of the operation.</param>
    /// <returns>The performance metrics for the specified operation.</returns>
    IEnumerable<PerformanceMetric> GetMetricsForOperation(string operationName);

    /// <summary>
    /// Resets all performance metrics.
    /// </summary>
    void ResetMetrics();

    /// <summary>
    /// Gets performance statistics summary.
    /// </summary>
    /// <returns>A summary of performance statistics.</returns>
    PerformanceStatisticsSummary GetStatisticsSummary();

    /// <summary>
    /// Gets whether performance monitoring is enabled.
    /// </summary>
    bool IsEnabled { get; set; }

    /// <summary>
    /// Gets or sets the interval for automatic metric collection.
    /// </summary>
    TimeSpan MetricCollectionInterval { get; set; }

    /// <summary>
    /// Starts automatic metric collection.
    /// </summary>
    void StartAutomaticCollection();

    /// <summary>
    /// Stops automatic metric collection.
    /// </summary>
    void StopAutomaticCollection();

    /// <summary>
    /// Event raised when a performance threshold is exceeded.
    /// </summary>
    event EventHandler<PerformanceThresholdExceededEventArgs>? ThresholdExceeded;
}

/// <summary>
/// Represents a performance metric.
/// </summary>
public class PerformanceMetric
{
    /// <summary>
    /// Gets or sets the name of the metric.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the value of the metric.
    /// </summary>
    public double Value { get; set; }

    /// <summary>
    /// Gets or sets the unit of measurement.
    /// </summary>
    public string Unit { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the timestamp when the metric was recorded.
    /// </summary>
    public DateTime Timestamp { get; set; }

    /// <summary>
    /// Gets or sets the operation associated with the metric.
    /// </summary>
    public string? OperationName { get; set; }

    /// <summary>
    /// Gets or sets additional metadata about the metric.
    /// </summary>
    public Dictionary<string, object> Metadata { get; set; } = new();

    /// <summary>
    /// Gets or sets the metric type.
    /// </summary>
    public PerformanceMetricType Type { get; set; }
}

/// <summary>
/// Represents the type of performance metric.
/// </summary>
public enum PerformanceMetricType
{
    /// <summary>
    /// Duration of an operation.
    /// </summary>
    Duration,

    /// <summary>
    /// Counter value.
    /// </summary>
    Counter,

    /// <summary>
    /// Memory usage.
    /// </summary>
    Memory,

    /// <summary>
    /// CPU usage.
    /// </summary>
    Cpu,

    /// <summary>
    /// Custom metric type.
    /// </summary>
    Custom
}

/// <summary>
/// Represents a summary of performance statistics.
/// </summary>
public class PerformanceStatisticsSummary
{
    /// <summary>
    /// Gets or sets the total analysis time.
    /// </summary>
    public TimeSpan TotalAnalysisTime { get; set; }

    /// <summary>
    /// Gets or sets the peak memory usage in bytes.
    /// </summary>
    public long PeakMemoryUsage { get; set; }

    /// <summary>
    /// Gets or sets the average memory usage in bytes.
    /// </summary>
    public long AverageMemoryUsage { get; set; }

    /// <summary>
    /// Gets or sets the average CPU usage percentage.
    /// </summary>
    public double AverageCpuUsage { get; set; }

    /// <summary>
    /// Gets or sets the number of operations performed.
    /// </summary>
    public long OperationsPerformed { get; set; }

    /// <summary>
    /// Gets or sets the number of symbols processed per second.
    /// </summary>
    public double SymbolsPerSecond { get; set; }

    /// <summary>
    /// Gets or sets the number of files processed per second.
    /// </summary>
    public double FilesPerSecond { get; set; }

    /// <summary>
    /// Gets or sets the cache hit ratio.
    /// </summary>
    public double CacheHitRatio { get; set; }

    /// <summary>
    /// Gets or sets performance warnings generated.
    /// </summary>
    public List<string> Warnings { get; set; } = new();

    /// <summary>
    /// Gets or sets performance errors generated.
    /// </summary>
    public List<string> Errors { get; set; } = new();
}

/// <summary>
/// Event arguments for performance threshold exceeded events.
/// </summary>
public class PerformanceThresholdExceededEventArgs : EventArgs
{
    /// <summary>
    /// Gets or sets the name of the metric that exceeded the threshold.
    /// </summary>
    public string MetricName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the value that exceeded the threshold.
    /// </summary>
    public double Value { get; set; }

    /// <summary>
    /// Gets or sets the threshold that was exceeded.
    /// </summary>
    public double Threshold { get; set; }

    /// <summary>
    /// Gets or sets the severity of the threshold breach.
    /// </summary>
    public ThresholdSeverity Severity { get; set; }

    /// <summary>
    /// Gets or sets additional context about the threshold breach.
    /// </summary>
    public string Context { get; set; } = string.Empty;
}

/// <summary>
/// Represents the severity of a performance threshold breach.
/// </summary>
public enum ThresholdSeverity
{
    /// <summary>
    /// Informational threshold breach.
    /// </summary>
    Info,

    /// <summary>
    /// Warning threshold breach.
    /// </summary>
    Warning,

    /// <summary>
    /// Critical threshold breach.
    /// </summary>
    Critical
}