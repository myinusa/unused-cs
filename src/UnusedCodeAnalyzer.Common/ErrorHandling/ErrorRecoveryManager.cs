using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

namespace UnusedCodeAnalyzer.Common.ErrorHandling;

/// <summary>
/// Manages error recovery strategies and provides mechanisms to recover from various error conditions.
/// Implements T126 - Create comprehensive error recovery mechanisms.
/// </summary>
public class ErrorRecoveryManager
{
    private readonly ILogger<ErrorRecoveryManager> _logger;
    private readonly Dictionary<Type, List<IRecoveryStrategy>> _recoveryStrategies = new();
    private readonly SemaphoreSlim _recoverySemaphore = new(1, 1);

    /// <summary>
    /// Initializes a new instance of the <see cref="ErrorRecoveryManager"/> class.
    /// </summary>
    /// <param name="logger">The logger.</param>
    public ErrorRecoveryManager(ILogger<ErrorRecoveryManager> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        RegisterDefaultStrategies();
    }

    /// <summary>
    /// Registers a recovery strategy for a specific exception type.
    /// </summary>
    /// <typeparam name="TException">The exception type.</typeparam>
    /// <param name="strategy">The recovery strategy.</param>
    public void RegisterStrategy<TException>(IRecoveryStrategy strategy) where TException : Exception
    {
        var exceptionType = typeof(TException);
        if (!_recoveryStrategies.ContainsKey(exceptionType))
        {
            _recoveryStrategies[exceptionType] = new List<IRecoveryStrategy>();
        }

        _recoveryStrategies[exceptionType].Add(strategy);
        _logger.LogDebug("Registered recovery strategy for {ExceptionType}", exceptionType.Name);
    }

    /// <summary>
    /// Attempts to recover from an exception using registered strategies.
    /// </summary>
    /// <param name="exception">The exception to recover from.</param>
    /// <param name="context">Recovery context information.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The recovery result.</returns>
    public async Task<RecoveryResult> TryRecoverAsync(
        Exception exception,
        RecoveryContext context,
        CancellationToken cancellationToken = default)
    {
        await _recoverySemaphore.WaitAsync(cancellationToken);
        try
        {
            _logger.LogInformation("Attempting recovery from {ExceptionType}: {Message}",
                exception.GetType().Name, exception.Message);

            var strategies = GetStrategiesForException(exception);
            if (strategies.Count == 0)
            {
                _logger.LogWarning("No recovery strategies found for {ExceptionType}", exception.GetType().Name);
                return RecoveryResult.NoRecoveryPossible("No recovery strategies available");
            }

            foreach (var strategy in strategies)
            {
                try
                {
                    _logger.LogDebug("Attempting recovery strategy: {StrategyType}", strategy.GetType().Name);

                    var result = await strategy.TryRecoverAsync(exception, context, cancellationToken);

                    if (result.IsSuccessful)
                    {
                        _logger.LogInformation("Recovery successful using strategy: {StrategyType}", strategy.GetType().Name);
                        return result;
                    }

                    _logger.LogDebug("Recovery strategy {StrategyType} failed: {Reason}",
                        strategy.GetType().Name, result.FailureReason);
                }
                catch (Exception strategyException)
                {
                    _logger.LogWarning(strategyException, "Recovery strategy {StrategyType} threw an exception",
                        strategy.GetType().Name);
                }
            }

            return RecoveryResult.NoRecoveryPossible("All recovery strategies failed");
        }
        finally
        {
            _recoverySemaphore.Release();
        }
    }

    /// <summary>
    /// Attempts to execute an operation with automatic recovery on failure.
    /// </summary>
    /// <typeparam name="T">The return type of the operation.</typeparam>
    /// <param name="operation">The operation to execute.</param>
    /// <param name="context">Recovery context.</param>
    /// <param name="maxAttempts">Maximum number of attempts including retries.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The result of the operation.</returns>
    public Task<T> ExecuteWithRecoveryAsync<T>(
        Func<Task<T>> operation,
        RecoveryContext context,
        int maxAttempts = 3,
        CancellationToken cancellationToken = default)
    {
        if (maxAttempts < 1)
            throw new ArgumentException("Max attempts must be at least 1", nameof(maxAttempts));

        return Task.Run(async () =>
        {
            var attempts = 0;
            Exception? lastException = null;

            while (attempts < maxAttempts)
            {
                attempts++;
                try
                {
                    _logger.LogDebug("Executing operation (attempt {Attempt}/{MaxAttempts})", attempts, maxAttempts);
                    return await operation();
                }
                catch (Exception ex) when (attempts < maxAttempts)
                {
                    lastException = ex;
                    _logger.LogWarning("Operation failed on attempt {Attempt}/{MaxAttempts}: {Message}",
                        attempts, maxAttempts, ex.Message);

                    var recoveryResult = await TryRecoverAsync(ex, context, cancellationToken);
                    if (!recoveryResult.IsSuccessful)
                    {
                        _logger.LogError("Recovery failed, cannot retry operation: {Reason}", recoveryResult.FailureReason);
                        break;
                    }

                    // Apply any recovery modifications to context
                    if (recoveryResult.ModifiedContext != null)
                    {
                        context = recoveryResult.ModifiedContext;
                    }

                    _logger.LogInformation("Recovery successful, retrying operation");
                }
            }

            _logger.LogError("Operation failed after {MaxAttempts} attempts", maxAttempts);
            throw new OperationFailedException($"Operation failed after {maxAttempts} attempts", lastException);
        });
    }

    /// <summary>
    /// Gets recovery strategies for a specific exception type.
    /// </summary>
    private List<IRecoveryStrategy> GetStrategiesForException(Exception exception)
    {
        var strategies = new List<IRecoveryStrategy>();
        var exceptionType = exception.GetType();

        // Get strategies for the exact exception type
        if (_recoveryStrategies.TryGetValue(exceptionType, out var exactStrategies))
        {
            strategies.AddRange(exactStrategies);
        }

        // Get strategies for base exception types
        var baseType = exceptionType.BaseType;
        while (baseType != null && baseType != typeof(object))
        {
            if (_recoveryStrategies.TryGetValue(baseType, out var baseStrategies))
            {
                strategies.AddRange(baseStrategies);
            }
            baseType = baseType.BaseType;
        }

        // Order by priority (higher first)
        return strategies.OrderByDescending(s => s.Priority).ToList();
    }

    /// <summary>
    /// Registers default recovery strategies for common scenarios.
    /// </summary>
    private void RegisterDefaultStrategies()
    {
        // File access recovery strategies
        RegisterStrategy<FileNotFoundException>(new FileNotFoundRecoveryStrategy());
        RegisterStrategy<UnauthorizedAccessException>(new FilePermissionRecoveryStrategy());
        RegisterStrategy<IOException>(new IoRecoveryStrategy());

        // Solution loading recovery strategies
        RegisterStrategy<InvalidOperationException>(new SolutionLoadRecoveryStrategy());

        // Timeout recovery strategies
        RegisterStrategy<TimeoutException>(new TimeoutRecoveryStrategy());

        // Memory recovery strategies
        RegisterStrategy<OutOfMemoryException>(new MemoryRecoveryStrategy());
    }
}

/// <summary>
/// Represents a recovery strategy for handling specific error conditions.
/// </summary>
public interface IRecoveryStrategy
{
    /// <summary>
    /// Gets the priority of this strategy (higher values are tried first).
    /// </summary>
    int Priority { get; }

    /// <summary>
    /// Attempts to recover from the specified exception.
    /// </summary>
    /// <param name="exception">The exception to recover from.</param>
    /// <param name="context">Recovery context.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The recovery result.</returns>
    Task<RecoveryResult> TryRecoverAsync(Exception exception, RecoveryContext context, CancellationToken cancellationToken = default);
}

/// <summary>
/// Represents the result of a recovery attempt.
/// </summary>
public class RecoveryResult
{
    /// <summary>
    /// Gets whether the recovery was successful.
    /// </summary>
    public bool IsSuccessful { get; }

    /// <summary>
    /// Gets the failure reason if recovery was not successful.
    /// </summary>
    public string? FailureReason { get; }

    /// <summary>
    /// Gets any modified context after recovery.
    /// </summary>
    public RecoveryContext? ModifiedContext { get; }

    /// <summary>
    /// Gets additional information about the recovery.
    /// </summary>
    public string? AdditionalInfo { get; }

    private RecoveryResult(
        bool isSuccessful,
        string? failureReason = null,
        RecoveryContext? modifiedContext = null,
        string? additionalInfo = null)
    {
        IsSuccessful = isSuccessful;
        FailureReason = failureReason;
        ModifiedContext = modifiedContext;
        AdditionalInfo = additionalInfo;
    }

    /// <summary>
    /// Creates a successful recovery result.
    /// </summary>
    public static RecoveryResult Successful(string? additionalInfo = null, RecoveryContext? modifiedContext = null)
    {
        return new RecoveryResult(true, null, modifiedContext, additionalInfo);
    }

    /// <summary>
    /// Creates a failed recovery result.
    /// </summary>
    public static RecoveryResult NoRecoveryPossible(string reason)
    {
        return new RecoveryResult(false, reason);
    }
}

/// <summary>
/// Context information for error recovery operations.
/// </summary>
public class RecoveryContext
{
    /// <summary>
    /// Gets or sets the original operation being performed.
    /// </summary>
    public string Operation { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the file path if applicable.
    /// </summary>
    public string? FilePath { get; set; }

    /// <summary>
    /// Gets or sets additional context data.
    /// </summary>
    public Dictionary<string, object> Data { get; set; } = new();

    /// <summary>
    /// Gets or sets retry attempt count.
    /// </summary>
    public int RetryAttempt { get; set; }

    /// <summary>
    /// Creates a copy of this context.
    /// </summary>
    public RecoveryContext Clone()
    {
        return new RecoveryContext
        {
            Operation = Operation,
            FilePath = FilePath,
            Data = new Dictionary<string, object>(Data),
            RetryAttempt = RetryAttempt
        };
    }
}

/// <summary>
/// Exception thrown when an operation fails after all recovery attempts.
/// </summary>
public class OperationFailedException : Exception
{
    public OperationFailedException(string message, Exception? innerException = null)
        : base(message, innerException)
    {
    }
}

// Recovery Strategy Implementations

/// <summary>
/// Recovery strategy for file not found errors.
/// </summary>
internal class FileNotFoundRecoveryStrategy : IRecoveryStrategy
{
    public int Priority => 100;

    public async Task<RecoveryResult> TryRecoverAsync(Exception exception, RecoveryContext context, CancellationToken cancellationToken = default)
    {
        if (exception is not FileNotFoundException fileNotFoundException)
            return RecoveryResult.NoRecoveryPossible("Not a file not found exception");

        if (string.IsNullOrEmpty(context.FilePath))
            return RecoveryResult.NoRecoveryPossible("No file path available");

        // Try alternative file paths
        var alternativePaths = GetAlternativeFilePaths(context.FilePath);

        foreach (var alternativePath in alternativePaths)
        {
            if (File.Exists(alternativePath))
            {
                var modifiedContext = context.Clone();
                modifiedContext.FilePath = alternativePath;
                modifiedContext.Data["OriginalFilePath"] = context.FilePath;

                return RecoveryResult.Successful(
                    $"Found alternative file path: {alternativePath}",
                    modifiedContext);
            }
        }

        return RecoveryResult.NoRecoveryPossible("No alternative file paths found");
    }

    private static string[] GetAlternativeFilePaths(string originalPath)
    {
        var alternatives = new List<string>();
        var directory = Path.GetDirectoryName(originalPath) ?? string.Empty;
        var fileName = Path.GetFileNameWithoutExtension(originalPath);
        var extension = Path.GetExtension(originalPath);

        // Try same directory with different case
        if (!string.IsNullOrEmpty(directory))
        {
            alternatives.Add(Path.Combine(directory, fileName.ToUpperInvariant() + extension));
            alternatives.Add(Path.Combine(directory, fileName.ToLowerInvariant() + extension));
        }

        // Try parent directories
        if (!string.IsNullOrEmpty(directory))
        {
            var parentDir = Directory.GetParent(directory)?.FullName;
            if (parentDir != null)
            {
                alternatives.Add(Path.Combine(parentDir, Path.GetFileName(originalPath)));
            }
        }

        return alternatives.ToArray();
    }
}

/// <summary>
/// Recovery strategy for file permission errors.
/// </summary>
internal class FilePermissionRecoveryStrategy : IRecoveryStrategy
{
    public int Priority => 90;

    public async Task<RecoveryResult> TryRecoverAsync(Exception exception, RecoveryContext context, CancellationToken cancellationToken = default)
    {
        if (exception is not UnauthorizedAccessException)
            return RecoveryResult.NoRecoveryPossible("Not an unauthorized access exception");

        if (string.IsNullOrEmpty(context.FilePath))
            return RecoveryResult.NoRecoveryPossible("No file path available");

        // Try to create the file in a temporary location
        var tempPath = Path.GetTempFileName();

        try
        {
            var modifiedContext = context.Clone();
            modifiedContext.FilePath = tempPath;
            modifiedContext.Data["IsTemporaryFile"] = true;
            modifiedContext.Data["OriginalFilePath"] = context.FilePath;

            return RecoveryResult.Successful(
                $"Using temporary file: {tempPath}",
                modifiedContext);
        }
        catch (Exception ex)
        {
            // Clean up temp file if creation failed
            if (File.Exists(tempPath))
            {
                try { File.Delete(tempPath); } catch { /* Ignore cleanup errors */ }
            }

            return RecoveryResult.NoRecoveryPossible($"Cannot create temporary file: {ex.Message}");
        }
    }
}

/// <summary>
/// Recovery strategy for I/O errors.
/// </summary>
internal class IoRecoveryStrategy : IRecoveryStrategy
{
    public int Priority => 80;

    public async Task<RecoveryResult> TryRecoverAsync(Exception exception, RecoveryContext context, CancellationToken cancellationToken = default)
    {
        if (exception is not IOException ioException)
            return RecoveryResult.NoRecoveryPossible("Not an I/O exception");

        // Add delay and retry
        var delay = TimeSpan.FromMilliseconds(100 * Math.Pow(2, context.RetryAttempt));

        try
        {
            await Task.Delay(delay, cancellationToken);

            var modifiedContext = context.Clone();
            modifiedContext.RetryAttempt++;

            return RecoveryResult.Successful(
                $"Retrying after {delay.TotalMilliseconds}ms delay",
                modifiedContext);
        }
        catch (OperationCanceledException)
        {
            return RecoveryResult.NoRecoveryPossible("Operation was cancelled");
        }
    }
}

/// <summary>
/// Recovery strategy for solution loading errors.
/// </summary>
internal class SolutionLoadRecoveryStrategy : IRecoveryStrategy
{
    public int Priority => 70;

    public async Task<RecoveryResult> TryRecoverAsync(Exception exception, RecoveryContext context, CancellationToken cancellationToken = default)
    {
        if (!exception.Message.Contains("MSBuild", StringComparison.OrdinalIgnoreCase))
            return RecoveryResult.NoRecoveryPossible("Not an MSBuild-related error");

        // Try to restore packages
        if (context.Data.ContainsKey("SolutionPath"))
        {
            var solutionPath = context.Data["SolutionPath"].ToString();
            if (!string.IsNullOrEmpty(solutionPath))
            {
                var modifiedContext = context.Clone();
                modifiedContext.Data["RestorePackages"] = true;

                return RecoveryResult.Successful(
                    "Will attempt to restore NuGet packages before retrying",
                    modifiedContext);
            }
        }

        return RecoveryResult.NoRecoveryPossible("No solution path available");
    }
}

/// <summary>
/// Recovery strategy for timeout errors.
/// </summary>
internal class TimeoutRecoveryStrategy : IRecoveryStrategy
{
    public int Priority => 60;

    public async Task<RecoveryResult> TryRecoverAsync(Exception exception, RecoveryContext context, CancellationToken cancellationToken = default)
    {
        if (exception is not TimeoutException)
            return RecoveryResult.NoRecoveryPossible("Not a timeout exception");

        // Increase timeout and retry
        var modifiedContext = context.Clone();
        modifiedContext.RetryAttempt++;

        // Double the timeout or set a maximum
        var currentTimeout = context.Data.GetValueOrDefault("Timeout", TimeSpan.FromMinutes(5)) as TimeSpan? ?? TimeSpan.FromMinutes(5);
        var newTimeout = TimeSpan.FromMinutes(Math.Min(currentTimeout.TotalMinutes * 2, 60));
        modifiedContext.Data["Timeout"] = newTimeout;

        return RecoveryResult.Successful(
            $"Increased timeout to {newTimeout.TotalMinutes} minutes",
            modifiedContext);
    }
}

/// <summary>
/// Recovery strategy for out of memory errors.
/// </summary>
internal class MemoryRecoveryStrategy : IRecoveryStrategy
{
    public int Priority => 50;

    public async Task<RecoveryResult> TryRecoverAsync(Exception exception, RecoveryContext context, CancellationToken cancellationToken = default)
    {
        if (exception is not OutOfMemoryException)
            return RecoveryResult.NoRecoveryPossible("Not an out of memory exception");

        // Force garbage collection and retry
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        await Task.Delay(1000, cancellationToken);

        var modifiedContext = context.Clone();
        modifiedContext.Data["ReducedMemoryMode"] = true;
        modifiedContext.RetryAttempt++;

        return RecoveryResult.Successful(
            "Attempted garbage collection, retrying in reduced memory mode",
            modifiedContext);
    }
}