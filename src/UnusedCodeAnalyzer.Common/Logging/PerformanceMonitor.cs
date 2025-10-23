using Microsoft.Extensions.Logging;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using System.Text.Json;
using MLogLevel = Microsoft.Extensions.Logging.LogLevel;

namespace UnusedCodeAnalyzer.Common.Logging;

/// <summary>
/// Provides performance monitoring capabilities for analysis operations.
/// </summary>
public class PerformanceMonitor : IDisposable
{
    private readonly ILogger _logger;
    private readonly LoggingConfiguration _configuration;
    private readonly string _correlationId;
    private readonly ConcurrentDictionary<string, PerformanceMetric> _metrics;
    private readonly ConcurrentDictionary<string, Stopwatch> _activeOperations;
    private readonly Timer _monitoringTimer;
    private readonly PerformanceTracker _tracker;
    private bool _disposed = false;

    /// <summary>
    /// Gets the total number of metrics collected.
    /// </summary>
    public int TotalMetricsCount => _metrics.Count;

    /// <summary>
    /// Gets the number of currently active operations.
    /// </summary>
    public int ActiveOperationsCount => _activeOperations.Count;

    /// <summary>
    /// Initializes a new instance of the PerformanceMonitor class.
    /// </summary>
    /// <param name="logger">The logger to use for performance logging.</param>
    /// <param name="configuration">The logging configuration.</param>
    /// <param name="correlationId">Optional correlation ID for the monitoring session.</param>
    public PerformanceMonitor(ILogger logger, LoggingConfiguration configuration, string? correlationId = null)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
        _correlationId = correlationId ?? Guid.NewGuid().ToString("N")[..8];
        _metrics = new ConcurrentDictionary<string, PerformanceMetric>();
        _activeOperations = new ConcurrentDictionary<string, Stopwatch>();
        _tracker = new PerformanceTracker();

        if (_configuration.EnablePerformanceLogging)
        {
            // Start periodic monitoring timer
            _monitoringTimer = new Timer(LogPeriodicMetrics, null, TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(30));
        }
    }

    /// <summary>
    /// Starts measuring a performance operation.
    /// </summary>
    /// <param name="operationName">The name of the operation to measure.</param>
    /// <param name="context">Additional context for the operation.</param>
    /// <returns>A disposable operation that will log the performance when disposed.</returns>
    public IDisposable StartOperation(string operationName, Dictionary<string, object>? context = null)
    {
        if (!_configuration.EnablePerformanceLogging)
        {
            return new NoOpOperation();
        }

        var operationId = $"{operationName}_{Guid.NewGuid():N}";
        var stopwatch = Stopwatch.StartNew();
        _activeOperations[operationId] = stopwatch;

        _logger.LogDebug("Started performance operation: {OperationId} - {OperationName}", operationId, operationName);

        return new PerformanceOperation(this, operationId, operationName, stopwatch, context);
    }

    /// <summary>
    /// Records a performance metric.
    /// </summary>
    /// <param name="metricName">The name of the metric.</param>
    /// <param name="value">The metric value.</param>
    /// <param name="unit">The unit of measurement.</param>
    /// <param name="context">Additional context for the metric.</param>
    public void RecordMetric(string metricName, double value, string unit = "ms", Dictionary<string, object>? context = null)
    {
        if (!_configuration.EnablePerformanceLogging)
            return;

        var metric = new PerformanceMetric
        {
            Name = metricName,
            Value = value,
            Unit = unit,
            Timestamp = DateTime.UtcNow,
            CorrelationId = _correlationId,
            Context = context ?? new Dictionary<string, object>()
        };

        // Add system context
        metric.Context["ProcessId"] = Environment.ProcessId;
        metric.Context["ThreadId"] = Environment.CurrentManagedThreadId;
        metric.Context["MemoryUsageMB"] = Math.Round(_tracker.GetCurrentMemoryUsage() / 1024.0 / 1024.0, 2);

        _metrics.AddOrUpdate($"{metricName}_{DateTime.UtcNow:yyyyMMddHHmmssfff}", metric, (_, _) => metric);

        _logger.LogDebug("Recorded performance metric: {MetricName} = {MetricValue} {MetricUnit}", metricName, value, unit);
    }

    /// <summary>
    /// Gets the current memory usage in bytes.
    /// </summary>
    /// <returns>Current memory usage in bytes.</returns>
    public long GetCurrentMemoryUsage()
    {
        return _tracker.GetCurrentMemoryUsage();
    }

    /// <summary>
    /// Gets the current CPU usage percentage.
    /// </summary>
    /// <returns>Current CPU usage percentage.</returns>
    public double GetCurrentCpuUsage()
    {
        return _tracker.GetCurrentCpuUsage();
    }

    /// <summary>
    /// Logs memory usage information.
    /// </summary>
    /// <param name="context">Additional context for the memory information.</param>
    public void LogMemoryUsage(Dictionary<string, object>? context = null)
    {
        if (!_configuration.EnablePerformanceLogging)
            return;

        var memoryUsage = GetCurrentMemoryUsage();
        var memoryInfo = new Dictionary<string, object>
        {
            ["MemoryUsageMB"] = Math.Round(memoryUsage / 1024.0 / 1024.0, 2),
            ["MemoryUsageGB"] = Math.Round(memoryUsage / 1024.0 / 1024.0 / 1024.0, 3),
            ["ProcessId"] = Environment.ProcessId,
            ["CorrelationId"] = _correlationId
        };

        if (context != null)
        {
            foreach (var kvp in context)
            {
                memoryInfo[kvp.Key] = kvp.Value;
            }
        }

        _logger.LogInformation("Memory usage: {MemoryUsageMB}MB (PID: {ProcessId})",
            memoryInfo["MemoryUsageMB"], memoryInfo["ProcessId"]);
    }

    /// <summary>
    /// Logs system performance information.
    /// </summary>
    /// <param name="context">Additional context for the system information.</param>
    public void LogSystemPerformance(Dictionary<string, object>? context = null)
    {
        if (!_configuration.EnablePerformanceLogging)
            return;

        var memoryUsage = GetCurrentMemoryUsage();
        var cpuUsage = GetCurrentCpuUsage();

        var systemInfo = new Dictionary<string, object>
        {
            ["MemoryUsageMB"] = Math.Round(memoryUsage / 1024.0 / 1024.0, 2),
            ["CpuUsagePercent"] = Math.Round(cpuUsage, 2),
            ["ProcessId"] = Environment.ProcessId,
            ["ThreadId"] = Environment.CurrentManagedThreadId,
            ["MachineName"] = Environment.MachineName,
            ["CorrelationId"] = _correlationId,
            ["TotalMetricsCount"] = _metrics.Count,
            ["ActiveOperationsCount"] = _activeOperations.Count
        };

        if (context != null)
        {
            foreach (var kvp in context)
            {
                systemInfo[kvp.Key] = kvp.Value;
            }
        }

        _logger.LogInformation("System performance: Memory={MemoryUsageMB}MB, CPU={CpuUsagePercent}%, Metrics={TotalMetricsCount}, Operations={ActiveOperationsCount}",
            systemInfo["MemoryUsageMB"], systemInfo["CpuUsagePercent"], systemInfo["TotalMetricsCount"], systemInfo["ActiveOperationsCount"]);
    }

    /// <summary>
    /// Generates a performance report.
    /// </summary>
    /// <returns>A string containing the performance report.</returns>
    public string GeneratePerformanceReport()
    {
        if (!_configuration.EnablePerformanceLogging || _metrics.IsEmpty)
            return "No performance metrics available.";

        var report = new System.Text.StringBuilder();
        report.AppendLine("=== Performance Report ===");
        report.AppendLine($"Correlation ID: {_correlationId}");
        report.AppendLine($"Report Generated: {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss UTC}");
        report.AppendLine($"Total Metrics: {_metrics.Count}");
        report.AppendLine();

        // Group metrics by name for analysis
        var groupedMetrics = _metrics.Values
            .GroupBy(m => m.Name)
            .OrderBy(g => g.Key);

        foreach (var group in groupedMetrics)
        {
            var values = group.Select(m => m.Value).ToList();
            report.AppendLine($"Metric: {group.Key}");
            report.AppendLine($"  Count: {values.Count}");
            report.AppendLine($"  Average: {Math.Round(values.Average(), 2)} {group.First().Unit}");
            report.AppendLine($"  Min: {Math.Round(values.Min(), 2)} {group.First().Unit}");
            report.AppendLine($"  Max: {Math.Round(values.Max(), 2)} {group.First().Unit}");
            report.AppendLine($"  Total: {Math.Round(values.Sum(), 2)} {group.First().Unit}");
            report.AppendLine();
        }

        return report.ToString();
    }

    /// <summary>
    /// Gets all metrics for a specific metric name.
    /// </summary>
    /// <param name="metricName">The name of the metric to retrieve.</param>
    /// <returns>A list of metrics with the specified name.</returns>
    public List<PerformanceMetric> GetMetricsByName(string metricName)
    {
        return _metrics.Values
            .Where(m => m.Name.Equals(metricName, StringComparison.OrdinalIgnoreCase))
            .OrderBy(m => m.Timestamp)
            .ToList();
    }

    /// <summary>
    /// Checks if performance thresholds are exceeded and logs warnings.
    /// </summary>
    /// <param name="thresholds">Performance thresholds to check against.</param>
    public void CheckPerformanceThresholds(PerformanceThresholds thresholds)
    {
        if (!_configuration.EnablePerformanceLogging)
            return;

        var memoryUsage = GetCurrentMemoryUsage() / 1024.0 / 1024.0; // Convert to MB
        var cpuUsage = GetCurrentCpuUsage();

        if (memoryUsage > thresholds.MemoryThresholdMb)
        {
            _logger.LogWarning("Memory usage threshold exceeded: {MemoryUsageMB}MB > {MemoryThresholdMB}MB",
                Math.Round(memoryUsage, 2), thresholds.MemoryThresholdMb);
        }

        if (cpuUsage > thresholds.CpuThresholdPercent)
        {
            _logger.LogWarning("CPU usage threshold exceeded: {CpuUsagePercent}% > {CpuThresholdPercent}%",
                Math.Round(cpuUsage, 2), thresholds.CpuThresholdPercent);
        }
    }

    private void LogPeriodicMetrics(object? state)
    {
        if (_disposed)
            return;

        try
        {
            LogSystemPerformance();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during periodic performance logging");
        }
    }

    internal void CompleteOperation(string operationId, string operationName, Stopwatch stopwatch, Dictionary<string, object>? context)
    {
        stopwatch.Stop();
        var elapsedMs = stopwatch.Elapsed.TotalMilliseconds;

        _activeOperations.TryRemove(operationId, out _);

        var metricContext = new Dictionary<string, object>
        {
            ["OperationName"] = operationName,
            ["OperationId"] = operationId,
            ["Success"] = true
        };

        if (context != null)
        {
            foreach (var kvp in context)
            {
                metricContext[kvp.Key] = kvp.Value;
            }
        }

        RecordMetric($"{operationName}_Duration", elapsedMs, "ms", metricContext);

        _logger.LogInformation("Completed operation: {OperationName} in {ElapsedMs}ms", operationName, elapsedMs);
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            _monitoringTimer?.Dispose();

            // Log final summary
            if (_configuration.EnablePerformanceLogging)
            {
                _logger.LogInformation("Performance monitoring session completed. Total metrics: {TotalMetrics}", _metrics.Count);
                var report = GeneratePerformanceReport();
                _logger.LogInformation("Final performance report:\n{PerformanceReport}", report);
            }

            _disposed = true;
        }
    }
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
    public string Unit { get; set; } = "ms";

    /// <summary>
    /// Gets or sets the timestamp when the metric was recorded.
    /// </summary>
    public DateTime Timestamp { get; set; }

    /// <summary>
    /// Gets or sets the correlation ID for the metric.
    /// </summary>
    public string CorrelationId { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets additional context for the metric.
    /// </summary>
    public Dictionary<string, object> Context { get; set; } = new();
}

/// <summary>
/// Performance thresholds for monitoring.
/// </summary>
public class PerformanceThresholds
{
    /// <summary>
    /// Gets or sets the memory usage threshold in MB.
    /// </summary>
    public double MemoryThresholdMb { get; set; } = 1024; // 1GB

    /// <summary>
    /// Gets or sets the CPU usage threshold in percentage.
    /// </summary>
    public double CpuThresholdPercent { get; set; } = 80;

    /// <summary>
    /// Gets or sets the operation duration threshold in milliseconds.
    /// </summary>
    public double OperationDurationThresholdMs { get; set; } = 30000; // 30 seconds
}

/// <summary>
/// Performance operation implementation.
/// </summary>
internal class PerformanceOperation : IDisposable
{
    private readonly PerformanceMonitor _monitor;
    private readonly string _operationId;
    private readonly string _operationName;
    private readonly Stopwatch _stopwatch;
    private readonly Dictionary<string, object>? _context;
    private bool _disposed = false;

    public PerformanceOperation(PerformanceMonitor monitor, string operationId, string operationName, Stopwatch stopwatch, Dictionary<string, object>? context)
    {
        _monitor = monitor;
        _operationId = operationId;
        _operationName = operationName;
        _stopwatch = stopwatch;
        _context = context;
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            _monitor.CompleteOperation(_operationId, _operationName, _stopwatch, _context);
            _disposed = true;
        }
    }
}

/// <summary>
/// No-operation implementation for when performance logging is disabled.
/// </summary>
internal class NoOpOperation : IDisposable
{
    public void Dispose()
    {
        // No operation
    }
}

/// <summary>
/// System performance tracker that provides low-level performance metrics.
/// </summary>
internal class PerformanceTracker
{
    private Process? _process;
    private PerformanceCounter? _cpuCounter;
    private DateTime _lastCpuCheck = DateTime.UtcNow;
    private TimeSpan _lastCpuTime = TimeSpan.Zero;

    public PerformanceTracker()
    {
        try
        {
            _process = Process.GetCurrentProcess();

            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                _cpuCounter = new PerformanceCounter("Processor", "% Processor Time", "_Total");
                // First call always returns 0, so we make an initial call
                _cpuCounter.NextValue();
            }
        }
        catch (Exception)
        {
            // Performance counters may not be available on all platforms
        }
    }

    public long GetCurrentMemoryUsage()
    {
        try
        {
            return _process?.WorkingSet64 ?? GC.GetTotalMemory(false);
        }
        catch
        {
            return GC.GetTotalMemory(false);
        }
    }

    public double GetCurrentCpuUsage()
    {
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows) && _cpuCounter != null)
        {
            try
            {
                return _cpuCounter.NextValue();
            }
            catch
            {
                return 0;
            }
        }

        // Fallback for non-Windows platforms
        try
        {
            var currentTime = DateTime.UtcNow;
            var currentCpuTime = _process?.TotalProcessorTime ?? TimeSpan.Zero;

            if (_lastCpuCheck != DateTime.MinValue)
            {
                var timeDiff = currentTime - _lastCpuCheck;
                var cpuDiff = currentCpuTime - _lastCpuTime;

                if (timeDiff.TotalMilliseconds > 0)
                {
                    return (cpuDiff.TotalMilliseconds / timeDiff.TotalMilliseconds) * 100 * Environment.ProcessorCount;
                }
            }

            _lastCpuCheck = currentTime;
            _lastCpuTime = currentCpuTime;

            return 0;
        }
        catch
        {
            return 0;
        }
    }

    public void Dispose()
    {
        _cpuCounter?.Dispose();
        _process?.Dispose();
    }
}