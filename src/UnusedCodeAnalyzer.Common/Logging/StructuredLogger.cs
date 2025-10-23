using Microsoft.Extensions.Logging;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text.Json;
using MLogLevel = Microsoft.Extensions.Logging.LogLevel;
using MSLogger = Microsoft.Extensions.Logging.ILogger;

namespace UnusedCodeAnalyzer.Common.Logging;

/// <summary>
/// Provides structured logging capabilities with correlation IDs and performance monitoring.
/// </summary>
public class StructuredLogger : IDisposable
{
    private readonly MSLogger _logger;
    private readonly LoggingConfiguration _configuration;
    private readonly string _correlationId;
    private readonly Dictionary<string, object> _globalProperties;
    private readonly ConcurrentDictionary<string, object> _sessionProperties;
    private bool _disposed = false;

    /// <summary>
    /// Gets the correlation ID for this logging session.
    /// </summary>
    public string CorrelationId => _correlationId;

    /// <summary>
    /// Gets the start time of the logging session.
    /// </summary>
    public DateTime SessionStartTime { get; }

    /// <summary>
    /// Initializes a new instance of the StructuredLogger class.
    /// </summary>
    /// <param name="logger">The underlying logger.</param>
    /// <param name="configuration">The logging configuration.</param>
    /// <param name="correlationId">Optional correlation ID. If not provided, a new one will be generated.</param>
    public StructuredLogger(MSLogger logger, LoggingConfiguration configuration, string? correlationId = null)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
        _correlationId = correlationId ?? GenerateCorrelationId();
        SessionStartTime = DateTime.UtcNow;
        _globalProperties = new Dictionary<string, object>();
        _sessionProperties = new ConcurrentDictionary<string, object>();

        // Add default global properties
        _globalProperties["CorrelationId"] = _correlationId;
        _globalProperties["SessionStartTime"] = SessionStartTime;
        _globalProperties["MachineName"] = Environment.MachineName;
        _globalProperties["ProcessId"] = Environment.ProcessId;
    }

    /// <summary>
    /// Adds a global property that will be included in all log entries.
    /// </summary>
    /// <param name="key">The property key.</param>
    /// <param name="value">The property value.</param>
    public void AddGlobalProperty(string key, object value)
    {
        _globalProperties[key] = value;
    }

    /// <summary>
    /// Adds a session property that can be modified during the logging session.
    /// </summary>
    /// <param name="key">The property key.</param>
    /// <param name="value">The property value.</param>
    public void AddSessionProperty(string key, object value)
    {
        _sessionProperties[key] = value;
    }

    /// <summary>
    /// Logs a structured message with the specified properties.
    /// </summary>
    /// <param name="level">The log level.</param>
    /// <param name="message">The message template.</param>
    /// <param name="properties">Additional properties to include.</param>
    public void LogStructured(MLogLevel level, string message, params (string Key, object Value)[] properties)
    {
        if (_disposed)
            return;

        var allProperties = new Dictionary<string, object>(_globalProperties);

        // Add session properties
        foreach (var kvp in _sessionProperties)
        {
            allProperties[kvp.Key] = kvp.Value;
        }

        // Add method properties
        foreach (var (key, value) in properties)
        {
            allProperties[key] = value;
        }

        // Add performance information if enabled
        if (_configuration.EnablePerformanceLogging)
        {
            allProperties["ElapsedFromStart"] = DateTime.UtcNow - SessionStartTime;
        }

        // Normalize file paths if enabled
        if (_configuration.NormalizeFilePaths)
        {
            allProperties = NormalizeFilePaths(allProperties);
        }

        LogWithProperties(level, message, allProperties);
    }

    /// <summary>
    /// Logs an information message.
    /// </summary>
    /// <param name="message">The message template.</param>
    /// <param name="properties">Additional properties.</param>
    public void LogInformation(string message, params (string Key, object Value)[] properties)
    {
        LogStructured(MLogLevel.Information, message, properties);
    }

    /// <summary>
    /// Logs a warning message.
    /// </summary>
    /// <param name="message">The message template.</param>
    /// <param name="properties">Additional properties.</param>
    public void LogWarning(string message, params (string Key, object Value)[] properties)
    {
        LogStructured(MLogLevel.Warning, message, properties);
    }

    /// <summary>
    /// Logs an error message.
    /// </summary>
    /// <param name="message">The message template.</param>
    /// <param name="exception">Optional exception.</param>
    /// <param name="properties">Additional properties.</param>
    public void LogError(string message, Exception? exception = null, params (string Key, object Value)[] properties)
    {
        var allProperties = properties.ToList();

        if (exception != null)
        {
            allProperties.Add(("ExceptionType", exception.GetType().Name));
            allProperties.Add(("ExceptionMessage", exception.Message));
            allProperties.Add(("ExceptionStackTrace", exception.StackTrace ?? string.Empty));
        }

        LogStructured(MLogLevel.Error, message, allProperties.ToArray());
    }

    /// <summary>
    /// Logs a performance metric.
    /// </summary>
    /// <param name="metricName">The name of the metric.</param>
    /// <param name="value">The metric value.</param>
    /// <param name="unit">The unit of measurement.</param>
    /// <param name="properties">Additional properties.</param>
    public void LogMetric(string metricName, double value, string unit = "ms", params (string Key, object Value)[] properties)
    {
        var allProperties = properties.ToList();
        allProperties.Add(("MetricName", metricName));
        allProperties.Add(("MetricValue", value));
        allProperties.Add(("MetricUnit", unit));
        allProperties.Add(("MetricTimestamp", DateTime.UtcNow));

        LogStructured(LogLevel.Information, $"Performance metric: {metricName} = {value} {unit}", allProperties.ToArray());
    }

    /// <summary>
    /// Creates a performance measurement scope.
    /// </summary>
    /// <param name="operationName">The name of the operation being measured.</param>
    /// <param name="properties">Additional properties to include.</param>
    /// <returns>A disposable scope that logs the elapsed time when disposed.</returns>
    public IDisposable MeasurePerformance(string operationName, params (string Key, object Value)[] properties)
    {
        return new PerformanceMeasurement(this, operationName, properties);
    }

    /// <summary>
    /// Logs analysis progress.
    /// </summary>
    /// <param name="current">The current progress value.</param>
    /// <param name="total">The total value.</param>
    /// <param name="operation">The operation in progress.</param>
    /// <param name="properties">Additional properties.</param>
    public void LogProgress(int current, int total, string operation, params (string Key, object Value)[] properties)
    {
        var percentage = total > 0 ? (double)current / total * 100 : 0;
        var allProperties = properties.ToList();
        allProperties.Add(("Current", current));
        allProperties.Add(("Total", total));
        allProperties.Add(("Percentage", Math.Round(percentage, 2)));
        allProperties.Add(("Operation", operation));

        LogStructured(MLogLevel.Information, $"Progress: {operation} - {current}/{total} ({percentage:F1}%)", allProperties.ToArray());
    }

    /// <summary>
    /// Logs file analysis information.
    /// </summary>
    /// <param name="filePath">The file being analyzed.</param>
    /// <param name="result">The analysis result.</param>
    /// <param name="properties">Additional properties.</param>
    public void LogFileAnalysis(string filePath, string result, params (string Key, object Value)[] properties)
    {
        var allProperties = properties.ToList();
        allProperties.Add(("FilePath", filePath));
        allProperties.Add(("AnalysisResult", result));
        allProperties.Add(("FileSize", new FileInfo(filePath).Length));

        LogStructured(MLogLevel.Information, $"File analysis: {filePath} -> {result}", allProperties.ToArray());
    }

    /// <summary>
    /// Logs symbol analysis information.
    /// </summary>
    /// <param name="symbolName">The symbol being analyzed.</param>
    /// <param name="symbolType">The type of symbol.</param>
    /// <param name="isUsed">Whether the symbol is used.</param>
    /// <param name="properties">Additional properties.</param>
    public void LogSymbolAnalysis(string symbolName, string symbolType, bool isUsed, params (string Key, object Value)[] properties)
    {
        var allProperties = properties.ToList();
        allProperties.Add(("SymbolName", symbolName));
        allProperties.Add(("SymbolType", symbolType));
        allProperties.Add(("IsUsed", isUsed));

        LogStructured(MLogLevel.Information, $"Symbol analysis: {symbolName} ({symbolType}) -> {(isUsed ? "Used" : "Unused")}", allProperties.ToArray());
    }

    /// <summary>
    /// Creates a new structured logger with additional context.
    /// </summary>
    /// <param name="context">Additional context properties.</param>
    /// <returns>A new structured logger with the additional context.</returns>
    public StructuredLogger WithContext(params (string Key, object Value)[] context)
    {
        var newLogger = new StructuredLogger(_logger, _configuration, _correlationId);

        // Copy existing properties
        foreach (var prop in _globalProperties)
        {
            newLogger._globalProperties[prop.Key] = prop.Value;
        }

        foreach (var prop in _sessionProperties)
        {
            newLogger._sessionProperties[prop.Key] = prop.Value;
        }

        // Add new context
        foreach (var (key, value) in context)
        {
            newLogger._globalProperties[key] = value;
        }

        return newLogger;
    }

    private void LogWithProperties(MLogLevel level, string message, Dictionary<string, object> properties)
    {
        if (_configuration.EnableStructuredLogging)
        {
            var jsonProperties = JsonSerializer.Serialize(properties, new JsonSerializerOptions
            {
                WriteIndented = false,
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            });
            message = $"{message} | Properties: {jsonProperties}";
        }

        _logger.Log(level, message);
    }

    private Dictionary<string, object> NormalizeFilePaths(Dictionary<string, object> properties)
    {
        var normalized = new Dictionary<string, object>(properties);
        var keysToNormalize = new[] { "FilePath", "Path", "SourcePath", "OutputPath", "ProjectPath" };

        foreach (var key in keysToNormalize)
        {
            if (normalized.TryGetValue(key, out var value) && value is string path)
            {
                normalized[key] = Path.GetFullPath(path);
            }
        }

        return normalized;
    }

    private static string GenerateCorrelationId()
    {
        return $"{DateTime.UtcNow:yyyyMMddHHmmss}_{Guid.NewGuid():N}";
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            // Log session summary
            var sessionDuration = DateTime.UtcNow - SessionStartTime;
            LogStructured(MLogLevel.Information, "Logging session completed",
                ("SessionDuration", sessionDuration.TotalMilliseconds),
                ("SessionDurationHuman", sessionDuration.ToString(@"hh\:mm\:ss\.fff")));

            _disposed = true;
        }
    }
}

/// <summary>
/// Performance measurement scope that logs elapsed time when disposed.
/// </summary>
internal class PerformanceMeasurement : IDisposable
{
    private readonly StructuredLogger _logger;
    private readonly string _operationName;
    private readonly Stopwatch _stopwatch;
    private readonly (string Key, object Value)[] _properties;
    private bool _disposed = false;

    public PerformanceMeasurement(StructuredLogger logger, string operationName, (string Key, object Value)[] properties)
    {
        _logger = logger;
        _operationName = operationName;
        _properties = properties;
        _stopwatch = Stopwatch.StartNew();

        _logger.LogStructured(LogLevel.Debug, $"Starting operation: {_operationName}", _properties);
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            _stopwatch.Stop();
            var elapsed = _stopwatch.Elapsed.TotalMilliseconds;

            var allProperties = _properties.ToList();
            allProperties.Add(("OperationName", _operationName));
            allProperties.Add(("ElapsedTimeMs", elapsed));
            allProperties.Add(("ElapsedTimeHuman", TimeSpan.FromMilliseconds(elapsed).ToString(@"hh\:mm\:ss\.fff")));

            _logger.LogStructured(LogLevel.Information, $"Completed operation: {_operationName}", allProperties.ToArray());
            _disposed = true;
        }
    }
}

/// <summary>
/// Interface for correlation ID providers.
/// </summary>
public interface ICorrelationIdProvider
{
    /// <summary>
    /// Gets the current correlation ID.
    /// </summary>
    string GetCorrelationId();

    /// <summary>
    /// Sets the correlation ID for the current context.
    /// </summary>
    /// <param name="correlationId">The correlation ID to set.</param>
    void SetCorrelationId(string correlationId);
}

/// <summary>
/// Default implementation of correlation ID provider.
/// </summary>
public class CorrelationIdProvider : ICorrelationIdProvider
{
    private readonly AsyncLocal<string> _correlationId = new();

    public CorrelationIdProvider(string? correlationId = null)
    {
        if (!string.IsNullOrEmpty(correlationId))
        {
            _correlationId.Value = correlationId;
        }
    }

    public string GetCorrelationId()
    {
        return _correlationId.Value ?? GenerateCorrelationId();
    }

    public void SetCorrelationId(string correlationId)
    {
        _correlationId.Value = correlationId ?? throw new ArgumentNullException(nameof(correlationId));
    }

    private static string GenerateCorrelationId()
    {
        return $"{DateTime.UtcNow:yyyyMMddHHmmss}_{Guid.NewGuid():N}";
    }
}

/// <summary>
/// Performance logging interface.
/// </summary>
public interface IPerformanceLogger
{
    /// <summary>
    /// Logs a performance metric.
    /// </summary>
    /// <param name="metricName">The name of the metric.</param>
    /// <param name="value">The metric value.</param>
    /// <param name="unit">The unit of measurement.</param>
    void LogMetric(string metricName, double value, string unit = "ms");

    /// <summary>
    /// Creates a performance measurement scope.
    /// </summary>
    /// <param name="operationName">The name of the operation.</param>
    /// <returns>A disposable scope.</returns>
    IDisposable MeasurePerformance(string operationName);
}

/// <summary>
/// Performance logger implementation.
/// </summary>
internal class PerformanceLogger : IPerformanceLogger
{
    private readonly MSLogger _logger;

    public PerformanceLogger(MSLogger logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public void LogMetric(string metricName, double value, string unit = "ms")
    {
        _logger.LogInformation("Performance metric: {MetricName} = {MetricValue} {MetricUnit}",
            metricName, value, unit);
    }

    public IDisposable MeasurePerformance(string operationName)
    {
        return new SimplePerformanceOperation(_logger, operationName);
    }
}

/// <summary>
/// Simple performance operation scope.
/// </summary>
internal class SimplePerformanceOperation : IDisposable
{
    private readonly ILogger _logger;
    private readonly string _operationName;
    private readonly Stopwatch _stopwatch;

    public SimplePerformanceOperation(ILogger logger, string operationName)
    {
        _logger = logger;
        _operationName = operationName;
        _stopwatch = Stopwatch.StartNew();

        _logger.LogDebug("Starting performance measurement for: {OperationName}", _operationName);
    }

    public void Dispose()
    {
        _stopwatch.Stop();
        var elapsed = _stopwatch.Elapsed.TotalMilliseconds;

        _logger.LogInformation("Performance measurement completed: {OperationName} took {ElapsedMs}ms",
            _operationName, elapsed);
    }
}