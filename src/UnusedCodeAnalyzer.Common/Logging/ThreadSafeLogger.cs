using Microsoft.Extensions.Logging;
using System.Collections.Concurrent;

namespace UnusedCodeAnalyzer.Common.Logging;

/// <summary>
/// Provides thread-safe logging utilities for parallel analysis operations.
/// </summary>
public class ThreadSafeLogger : IDisposable
{
    private readonly ILogger _logger;
    private readonly LoggingConfiguration _configuration;
    private readonly string _correlationId;
    private readonly AsyncLocal<Dictionary<string, object>> _localContext;
    private readonly ConcurrentQueue<LogEntry> _pendingLogs;
    private readonly SemaphoreSlim _flushSemaphore;
    private readonly Timer _flushTimer;
    private readonly object _disposeLock = new object();
    private volatile bool _disposed = false;

    /// <summary>
    /// Gets the number of pending log entries.
    /// </summary>
    public int PendingLogsCount => _pendingLogs.Count;

    /// <summary>
    /// Initializes a new instance of the ThreadSafeLogger class.
    /// </summary>
    /// <param name="logger">The underlying logger.</param>
    /// <param name="configuration">The logging configuration.</param>
    /// <param name="correlationId">Optional correlation ID for the logging session.</param>
    public ThreadSafeLogger(ILogger logger, LoggingConfiguration configuration, string? correlationId = null)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
        _correlationId = correlationId ?? Guid.NewGuid().ToString("N")[..8];
        _localContext = new AsyncLocal<Dictionary<string, object>>();
        _pendingLogs = new ConcurrentQueue<LogEntry>();
        _flushSemaphore = new SemaphoreSlim(1, 1);

        // Initialize local context
        _localContext.Value = new Dictionary<string, object>
        {
            ["CorrelationId"] = _correlationId,
            ["ThreadId"] = Environment.CurrentManagedThreadId
        };

        // Set up periodic flush timer
        if (_configuration.EnableThreadSafeLogging)
        {
            _flushTimer = new Timer(FlushPendingLogs, null, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(1));
        }
    }

    /// <summary>
    /// Logs a message in a thread-safe manner.
    /// </summary>
    /// <param name="level">The log level.</param>
    /// <param name="message">The message template.</param>
    /// <param name="args">Message arguments.</param>
    public void LogThreadSafe(LogLevel level, string message, params object[] args)
    {
        if (_disposed || !_configuration.EnableThreadSafeLogging)
        {
            _logger.Log(level, message, args);
            return;
        }

        var logEntry = CreateLogEntry(level, message, args);
        _pendingLogs.Enqueue(logEntry);

        // Flush immediately for critical logs
        if (level >= LogLevel.Warning)
        {
            _ = Task.Run(() => FlushPendingLogs());
        }
    }

    /// <summary>
    /// Logs an information message in a thread-safe manner.
    /// </summary>
    /// <param name="message">The message template.</param>
    /// <param name="args">Message arguments.</param>
    public void LogInformationThreadSafe(string message, params object[] args)
    {
        LogThreadSafe(LogLevel.Information, message, args);
    }

    /// <summary>
    /// Logs a warning message in a thread-safe manner.
    /// </summary>
    /// <param name="message">The message template.</param>
    /// <param name="args">Message arguments.</param>
    public void LogWarningThreadSafe(string message, params object[] args)
    {
        LogThreadSafe(LogLevel.Warning, message, args);
    }

    /// <summary>
    /// Logs an error message in a thread-safe manner.
    /// </summary>
    /// <param name="message">The message template.</param>
    /// <param name="args">Message arguments.</param>
    public void LogErrorThreadSafe(string message, params object[] args)
    {
        LogThreadSafe(LogLevel.Error, message, args);
    }

    /// <summary>
    /// Logs an error message with an exception in a thread-safe manner.
    /// </summary>
    /// <param name="exception">The exception to log.</param>
    /// <param name="message">The message template.</param>
    /// <param name="args">Message arguments.</param>
    public void LogErrorThreadSafe(Exception exception, string message, params object[] args)
    {
        if (_disposed || !_configuration.EnableThreadSafeLogging)
        {
            _logger.LogError(exception, message, args);
            return;
        }

        var logEntry = CreateLogEntry(LogLevel.Error, message, args, exception);
        _pendingLogs.Enqueue(logEntry);

        // Flush immediately for errors
        _ = Task.Run(() => FlushPendingLogs());
    }

    /// <summary>
    /// Logs a message with thread context in a thread-safe manner.
    /// </summary>
    /// <param name="level">The log level.</param>
    /// <param name="message">The message template.</param>
    /// <param name="context">Additional context to include.</param>
    /// <param name="args">Message arguments.</param>
    public void LogWithThreadContext(LogLevel level, string message, Dictionary<string, object>? context, params object[] args)
    {
        if (_disposed)
            return;

        // Store current context
        var originalContext = _localContext.Value;

        try
        {
            // Merge provided context with local context
            var mergedContext = new Dictionary<string, object>(originalContext);
            if (context != null)
            {
                foreach (var kvp in context)
                {
                    mergedContext[kvp.Key] = kvp.Value;
                }
            }

            _localContext.Value = mergedContext;

            var logEntry = CreateLogEntry(level, message, args);
            logEntry.Context = mergedContext;

            _pendingLogs.Enqueue(logEntry);

            // Flush immediately for critical logs
            if (level >= LogLevel.Warning)
            {
                _ = Task.Run(() => FlushPendingLogs());
            }
        }
        finally
        {
            // Restore original context
            _localContext.Value = originalContext;
        }
    }

    /// <summary>
    /// Starts a parallel operation with thread-safe logging.
    /// </summary>
    /// <typeparam name="T">The type of result returned by the operation.</typeparam>
    /// <param name="operationName">The name of the operation.</param>
    /// <param name="operation">The operation to execute.</param>
    /// <param name="context">Additional context for the operation.</param>
    /// <returns>A task representing the operation result.</returns>
    public async Task<T> LogParallelOperationAsync<T>(string operationName, Func<Task<T>> operation, Dictionary<string, object>? context = null)
    {
        if (_disposed)
            throw new ObjectDisposedException(nameof(ThreadSafeLogger));

        var operationId = $"{operationName}_{Guid.NewGuid():N}";
        var startTime = DateTime.UtcNow;

        // Set operation context
        var operationContext = new Dictionary<string, object>
        {
            ["OperationName"] = operationName,
            ["OperationId"] = operationId,
            ["StartTime"] = startTime,
            ["ThreadId"] = Environment.CurrentManagedThreadId
        };

        if (context != null)
        {
            foreach (var kvp in context)
            {
                operationContext[kvp.Key] = kvp.Value;
            }
        }

        LogWithThreadContext(LogLevel.Information, $"Starting parallel operation: {operationName}", operationContext);

        try
        {
            var result = await operation().ConfigureAwait(false);

            var elapsed = DateTime.UtcNow - startTime;
            operationContext["ElapsedMs"] = elapsed.TotalMilliseconds;
            operationContext["Success"] = true;

            LogWithThreadContext(LogLevel.Information, $"Completed parallel operation: {operationName} in {elapsed.TotalMilliseconds:F2}ms", operationContext);

            return result;
        }
        catch (Exception ex)
        {
            var elapsed = DateTime.UtcNow - startTime;
            operationContext["ElapsedMs"] = elapsed.TotalMilliseconds;
            operationContext["Success"] = false;
            operationContext["ExceptionType"] = ex.GetType().Name;
            operationContext["ExceptionMessage"] = ex.Message;

            LogWithThreadContext(LogLevel.Error, $"Failed parallel operation: {operationName} after {elapsed.TotalMilliseconds:F2}ms", operationContext);

            throw;
        }
    }

    /// <summary>
    /// Starts a parallel operation with thread-safe logging (synchronous version).
    /// </summary>
    /// <typeparam name="T">The type of result returned by the operation.</typeparam>
    /// <param name="operationName">The name of the operation.</param>
    /// <param name="operation">The operation to execute.</param>
    /// <param name="context">Additional context for the operation.</param>
    /// <returns>The operation result.</returns>
    public T LogParallelOperation<T>(string operationName, Func<T> operation, Dictionary<string, object>? context = null)
    {
        if (_disposed)
            throw new ObjectDisposedException(nameof(ThreadSafeLogger));

        var operationId = $"{operationName}_{Guid.NewGuid():N}";
        var startTime = DateTime.UtcNow;

        // Set operation context
        var operationContext = new Dictionary<string, object>
        {
            ["OperationName"] = operationName,
            ["OperationId"] = operationId,
            ["StartTime"] = startTime,
            ["ThreadId"] = Environment.CurrentManagedThreadId
        };

        if (context != null)
        {
            foreach (var kvp in context)
            {
                operationContext[kvp.Key] = kvp.Value;
            }
        }

        LogWithThreadContext(LogLevel.Information, $"Starting parallel operation: {operationName}", operationContext);

        try
        {
            var result = operation();

            var elapsed = DateTime.UtcNow - startTime;
            operationContext["ElapsedMs"] = elapsed.TotalMilliseconds;
            operationContext["Success"] = true;

            LogWithThreadContext(LogLevel.Information, $"Completed parallel operation: {operationName} in {elapsed.TotalMilliseconds:F2}ms", operationContext);

            return result;
        }
        catch (Exception ex)
        {
            var elapsed = DateTime.UtcNow - startTime;
            operationContext["ElapsedMs"] = elapsed.TotalMilliseconds;
            operationContext["Success"] = false;
            operationContext["ExceptionType"] = ex.GetType().Name;
            operationContext["ExceptionMessage"] = ex.Message;

            LogWithThreadContext(LogLevel.Error, $"Failed parallel operation: {operationName} after {elapsed.TotalMilliseconds:F2}ms", operationContext);

            throw;
        }
    }

    /// <summary>
    /// Adds context to the current thread's logging context.
    /// </summary>
    /// <param name="key">The context key.</param>
    /// <param name="value">The context value.</param>
    public void AddThreadContext(string key, object value)
    {
        if (_disposed)
            return;

        var context = _localContext.Value ?? new Dictionary<string, object>();
        context[key] = value;
        _localContext.Value = context;
    }

    /// <summary>
    /// Removes context from the current thread's logging context.
    /// </summary>
    /// <param name="key">The context key to remove.</param>
    public void RemoveThreadContext(string key)
    {
        if (_disposed)
            return;

        var context = _localContext.Value;
        if (context != null)
        {
            context.Remove(key);
        }
    }

    /// <summary>
    /// Clears the current thread's logging context.
    /// </summary>
    public void ClearThreadContext()
    {
        if (_disposed)
            return;

        _localContext.Value = new Dictionary<string, object>
        {
            ["CorrelationId"] = _correlationId,
            ["ThreadId"] = Environment.CurrentManagedThreadId
        };
    }

    /// <summary>
    /// Flushes all pending log entries.
    /// </summary>
    /// <returns>A task representing the flush operation.</returns>
    public async Task FlushAsync()
    {
        if (_disposed)
            return;

        await _flushSemaphore.WaitAsync().ConfigureAwait(false);
        try
        {
            await Task.Run(() => FlushPendingLogs()).ConfigureAwait(false);
        }
        finally
        {
            _flushSemaphore.Release();
        }
    }

    private LogEntry CreateLogEntry(LogLevel level, string message, object[] args, Exception? exception = null)
    {
        return new LogEntry
        {
            Timestamp = DateTime.UtcNow,
            Level = level,
            Message = message,
            Arguments = args,
            Exception = exception,
            Context = new Dictionary<string, object>(_localContext.Value ?? new Dictionary<string, object>()),
            ThreadId = Environment.CurrentManagedThreadId,
            ProcessId = Environment.ProcessId
        };
    }

    private void FlushPendingLogs(object? state = null)
    {
        if (_disposed || _pendingLogs.IsEmpty)
            return;

        if (!_flushSemaphore.Wait(0))
            return; // Skip flush if semaphore is not immediately available

        try
        {
            var entries = new List<LogEntry>();

            // Dequeue all pending entries
            while (_pendingLogs.TryDequeue(out var entry))
            {
                entries.Add(entry);
            }

            // Group entries by log level for efficient processing
            var groupedEntries = entries.GroupBy(e => e.Level);

            foreach (var group in groupedEntries)
            {
                foreach (var entry in group)
                {
                    try
                    {
                        // Build the log message with context
                        var formattedMessage = FormatLogMessage(entry);

                        if (entry.Exception != null)
                        {
                            _logger.Log(entry.Level, entry.Exception, formattedMessage);
                        }
                        else
                        {
                            _logger.Log(entry.Level, formattedMessage);
                        }
                    }
                    catch (Exception ex)
                    {
                        // Fallback logging if formatting fails
                        _logger.LogError(ex, "Failed to format and log entry: {Message}", entry.Message);
                    }
                }
            }
        }
        finally
        {
            _flushSemaphore.Release();
        }
    }

    private string FormatLogMessage(LogEntry entry)
    {
        var formattedMessage = entry.Message;

        // Format message with arguments
        if (entry.Arguments?.Any() == true)
        {
            try
            {
                formattedMessage = string.Format(formattedMessage, entry.Arguments);
            }
            catch
            {
                // If formatting fails, use the original message
            }
        }

        // Add context information if available
        if (entry.Context?.Any() == true)
        {
            var contextParts = new List<string>();

            foreach (var kvp in entry.Context.OrderBy(kvp => kvp.Key))
            {
                if (kvp.Key != "Message" && kvp.Key != "Exception")
                {
                    contextParts.Add($"{kvp.Key}={kvp.Value}");
                }
            }

            if (contextParts.Any())
            {
                formattedMessage = $"{formattedMessage} [{string.Join(", ", contextParts)}]";
            }
        }

        // Add thread information for debugging
        if (entry.Level >= LogLevel.Warning)
        {
            formattedMessage = $"[T{entry.ThreadId}] {formattedMessage}";
        }

        return formattedMessage;
    }

    public void Dispose()
    {
        lock (_disposeLock)
        {
            if (!_disposed)
            {
                _disposed = true;

                // Flush any remaining logs
                try
                {
                    _flushSemaphore.Wait(TimeSpan.FromSeconds(5));
                    FlushPendingLogs();
                }
                catch
                {
                    // Ignore disposal errors
                }
                finally
                {
                    _flushSemaphore.Dispose();
                    _flushTimer?.Dispose();
                    _flushSemaphore.Dispose();
                }

                _logger.LogInformation("Thread-safe logging session completed. CorrelationId: {CorrelationId}", _correlationId);
            }
        }
    }
}

/// <summary>
/// Represents a log entry in the thread-safe logging system.
/// </summary>
internal class LogEntry
{
    /// <summary>
    /// Gets or sets the timestamp of the log entry.
    /// </summary>
    public DateTime Timestamp { get; set; }

    /// <summary>
    /// Gets or sets the log level.
    /// </summary>
    public LogLevel Level { get; set; }

    /// <summary>
    /// Gets or sets the log message.
    /// </summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the message arguments.
    /// </summary>
    public object[]? Arguments { get; set; }

    /// <summary>
    /// Gets or sets the exception (if any).
    /// </summary>
    public Exception? Exception { get; set; }

    /// <summary>
    /// Gets or sets the context information.
    /// </summary>
    public Dictionary<string, object> Context { get; set; } = new();

    /// <summary>
    /// Gets or sets the thread ID.
    /// </summary>
    public int ThreadId { get; set; }

    /// <summary>
    /// Gets or sets the process ID.
    /// </summary>
    public int ProcessId { get; set; }
}

/// <summary>
/// Extension methods for creating thread-safe loggers.
/// </summary>
public static class ThreadSafeLoggerExtensions
{
    /// <summary>
    /// Creates a thread-safe logger.
    /// </summary>
    /// <param name="logger">The base logger.</param>
    /// <param name="configuration">The logging configuration.</param>
    /// <param name="correlationId">Optional correlation ID.</param>
    /// <returns>A thread-safe logger.</returns>
    public static ThreadSafeLogger AsThreadSafe(this ILogger logger, LoggingConfiguration configuration, string? correlationId = null)
    {
        return new ThreadSafeLogger(logger, configuration, correlationId);
    }

    /// <summary>
    /// Logs a parallel operation with automatic timing and error handling.
    /// </summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="logger">The thread-safe logger.</param>
    /// <param name="operationName">The operation name.</param>
    /// <param name="operation">The operation to execute.</param>
    /// <param name="context">Additional context.</param>
    /// <returns>A task representing the operation result.</returns>
    public static async Task<T> LogParallelAsync<T>(this ThreadSafeLogger logger, string operationName, Func<Task<T>> operation, Dictionary<string, object>? context = null)
    {
        return await logger.LogParallelOperationAsync(operationName, operation, context).ConfigureAwait(false);
    }

    /// <summary>
    /// Logs a parallel operation with automatic timing and error handling (synchronous).
    /// </summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="logger">The thread-safe logger.</param>
    /// <param name="operationName">The operation name.</param>
    /// <param name="operation">The operation to execute.</param>
    /// <param name="context">Additional context.</param>
    /// <returns>The operation result.</returns>
    public static T LogParallel<T>(this ThreadSafeLogger logger, string operationName, Func<T> operation, Dictionary<string, object>? context = null)
    {
        return logger.LogParallelOperation(operationName, operation, context);
    }
}