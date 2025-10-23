using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using UnusedCodeAnalyzer.Core.Interfaces;
using UnusedCodeAnalyzer.Core.Models.Analysis;
using UnusedCodeAnalyzer.Common.Logging;

namespace UnusedCodeAnalyzer.CLI.Services;

/// <summary>
/// Enhanced progress reporting service for long-running analysis operations.
/// Implements T121 - Add progress reporting to CLI.
/// </summary>
public class ProgressReporter : IProgressReporter, IDisposable
{
    private readonly ILogger<ProgressReporter> _logger;
    private readonly IConsoleReporter _consoleReporter;
    private readonly object _lock = new();
    private readonly Dictionary<string, Stopwatch> _stepTimers = new();
    private readonly SemaphoreSlim _progressSemaphore = new(1, 1);
    private readonly Dictionary<string, int> _stepCounts = new();
    private readonly Dictionary<string, int> _stepIndexes = new();

    private CancellationTokenSource? _spinnerCts;
    private Task? _spinnerTask;
    private bool _disposed;
    private ProgressContext? _currentContext;

    /// <summary>
    /// Initializes a new instance of the <see cref="ProgressReporter"/> class.
    /// </summary>
    /// <param name="logger">The logger.</param>
    /// <param name="consoleReporter">The console reporter.</param>
    public ProgressReporter(ILogger<ProgressReporter> logger, IConsoleReporter consoleReporter)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _consoleReporter = consoleReporter ?? throw new ArgumentNullException(nameof(consoleReporter));
    }

    /// <summary>
    /// Gets or sets the minimum progress update interval.
    /// </summary>
    public TimeSpan MinimumUpdateInterval { get; set; } = TimeSpan.FromMilliseconds(100);

    /// <summary>
    /// Gets or sets whether to show time estimates.
    /// </summary>
    public bool ShowTimeEstimates { get; set; } = true;

    /// <summary>
    /// Gets or sets whether to show performance metrics.
    /// </summary>
    public bool ShowPerformanceMetrics { get; set; } = true;

    /// <inheritdoc />
    public async Task ReportProgressAsync(
        string currentStep,
        int totalSteps,
        string currentItem,
        int totalItems,
        string? additionalInfo = null,
        CancellationToken cancellationToken = default)
    {
        if (_disposed)
            return;

        await _progressSemaphore.WaitAsync(cancellationToken);
        try
        {
            // Update step and item counters
            _stepCounts.TryGetValue(currentStep, out var stepNumber);
            _stepCounts[currentStep] = stepNumber + 1;

            _stepIndexes.TryGetValue(currentStep, out var stepIndex);
            _stepIndexes[currentStep] = stepIndex + 1;

            // Update timing information
            UpdateStepTiming(currentStep);

            // Create rich progress context
            _currentContext = new ProgressContext
            {
                CurrentStep = currentStep,
                CurrentStepNumber = stepNumber,
                TotalSteps = totalSteps,
                CurrentItem = currentItem,
                CurrentItemIndex = stepIndex,
                TotalItems = totalItems,
                AdditionalInfo = additionalInfo,
                Timestamp = DateTime.UtcNow,
                ElapsedTime = GetTotalElapsedTime(),
                StepTimings = GetStepTimings()
            };

            // Generate enhanced progress output
            var progressMessage = GenerateProgressMessage(_currentContext);

            // Report to console
            await _consoleReporter.ReportProgressAsync(
                currentStep, totalSteps, currentItem, totalItems, additionalInfo, cancellationToken);

            // Log progress at debug level
            _logger.LogDebug("Analysis progress: {Step} ({CurrentStep}/{TotalSteps}) - {Item} ({CurrentItem}/{TotalItems})",
                currentStep, currentStep, totalSteps, currentItem, currentItem, totalItems);

            // Show performance metrics if enabled
            if (ShowPerformanceMetrics && _currentContext.ElapsedTime != TimeSpan.Zero)
            {
                var itemsPerSecond = totalItems / _currentContext.ElapsedTime.TotalSeconds;
                _logger.LogDebug("Performance: {ItemsPerSecond:F2} items/second", itemsPerSecond);
            }
        }
        finally
        {
            _progressSemaphore.Release();
        }
    }

    /// <inheritdoc />
    public IDisposable StartProgressSpinner(string message, CancellationToken cancellationToken = default)
    {
        if (_disposed)
            return new EmptyDisposable();

        _spinnerCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        _spinnerTask = Task.Run(async () =>
        {
            var spinner = new[] { '|', '/', '-', '\\' };
            var index = 0;

            while (!_spinnerCts.Token.IsCancellationRequested)
            {
                await _consoleReporter.ReportVerboseAsync(
                    $"{message} {spinner[index % spinner.Length]}", _spinnerCts.Token);

                await Task.Delay(100, _spinnerCts.Token);
                index++;
            }
        }, _spinnerCts.Token);

        return new ProgressSpinnerDisposable(_spinnerCts, _spinnerTask);
    }

    /// <inheritdoc />
    public async Task ReportPhaseStartAsync(string phaseName, int totalItems, CancellationToken cancellationToken = default)
    {
        if (_disposed)
            return;

        lock (_lock)
        {
            _stepTimers[phaseName] = Stopwatch.StartNew();
        }

        await _consoleReporter.ReportInfoAsync(
            $"Starting {phaseName} ({totalItems} items)...", cancellationToken);

        _logger.LogInformation("Started analysis phase: {PhaseName} with {TotalItems} items", phaseName, totalItems);
    }

    /// <inheritdoc />
    public async Task ReportPhaseCompleteAsync(string phaseName, int processedItems, CancellationToken cancellationToken = default)
    {
        if (_disposed)
            return;

        TimeSpan? phaseTime = null;
        lock (_lock)
        {
            if (_stepTimers.TryGetValue(phaseName, out var timer))
            {
                timer.Stop();
                phaseTime = timer.Elapsed;
                _stepTimers.Remove(phaseName);
            }
        }

        var message = $"Completed {phaseName} ({processedItems} items processed)";
        if (phaseTime.HasValue && ShowPerformanceMetrics)
        {
            message += $" in {phaseTime.Value.TotalSeconds:F1}s";

            if (phaseTime.Value.TotalSeconds > 0)
            {
                var itemsPerSecond = processedItems / phaseTime.Value.TotalSeconds;
                message += $" ({itemsPerSecond:F1} items/sec)";
            }
        }

        await _consoleReporter.ReportInfoAsync(message, cancellationToken);
        _logger.LogInformation("Completed analysis phase: {PhaseName} - {ProcessedItems} items in {ElapsedTime}",
            phaseName, processedItems, phaseTime?.ToString(@"hh\:mm\:ss"));
    }

    /// <inheritdoc />
    public async Task ReportAnalysisStartAsync(string solutionPath, int projectCount, CancellationToken cancellationToken = default)
    {
        if (_disposed)
            return;

        await _consoleReporter.ReportInfoAsync(
            $"Analyzing solution: {Path.GetFileName(solutionPath)} ({projectCount} projects)", cancellationToken);

        await _consoleReporter.ReportVerboseAsync(
            $"Solution path: {solutionPath}", cancellationToken);

        _logger.LogInformation("Analysis started for solution: {SolutionPath} with {ProjectCount} projects",
            solutionPath, projectCount);
    }

    /// <inheritdoc />
    public async Task ReportAnalysisCompleteAsync(SolutionAnalysis analysis, TimeSpan totalTime, CancellationToken cancellationToken = default)
    {
        if (_disposed)
            return;

        var summary = new StringBuilder();
        summary.AppendLine($"Analysis completed in {totalTime.TotalSeconds:F1} seconds");
        summary.AppendLine($"Projects analyzed: {analysis.Projects.Count}");
        summary.AppendLine($"Total files scanned: {analysis.Statistics.TotalFiles}");
        summary.AppendLine($"Unused symbols found: {analysis.Statistics.UnusedSymbols}");
        summary.AppendLine($"Unused files found: {analysis.Statistics.UnusedFiles}");

        if (analysis.Statistics.TotalFiles > 0)
        {
            var filesPerSecond = analysis.Statistics.TotalFiles / totalTime.TotalSeconds;
            summary.AppendLine($"Average processing rate: {filesPerSecond:F1} files/second");
        }

        await _consoleReporter.ReportInfoAsync(summary.ToString(), cancellationToken);

        _logger.LogInformation("Analysis completed: {TotalFiles} files analyzed in {TotalTime}s - {UnusedSymbols} unused symbols, {UnusedFiles} unused files",
            analysis.Statistics.TotalFiles, totalTime.TotalSeconds, analysis.Statistics.UnusedSymbols, analysis.Statistics.UnusedFiles);
    }

    /// <inheritdoc />
    public async Task ReportErrorAsync(string message, Exception? exception = null, CancellationToken cancellationToken = default)
    {
        if (_disposed)
            return;

        await _consoleReporter.ReportErrorAsync(message, exception, cancellationToken);
        _logger.LogError(exception, "Analysis error: {Message}", message);
    }

    /// <inheritdoc />
    public async Task ReportWarningAsync(string message, CancellationToken cancellationToken = default)
    {
        if (_disposed)
            return;

        await _consoleReporter.ReportWarningAsync(message, cancellationToken);
        _logger.LogWarning("Analysis warning: {Message}", message);
    }

    private void UpdateStepTiming(string stepName)
    {
        lock (_lock)
        {
            if (!_stepTimers.ContainsKey(stepName))
            {
                _stepTimers[stepName] = Stopwatch.StartNew();
            }
        }
    }

    private TimeSpan GetTotalElapsedTime()
    {
        lock (_lock)
        {
            return _stepTimers.Values.Where(t => t.IsRunning).FirstOrDefault()?.Elapsed ?? TimeSpan.Zero;
        }
    }

    private Dictionary<string, TimeSpan> GetStepTimings()
    {
        lock (_lock)
        {
            return _stepTimers.ToDictionary(
                kvp => kvp.Key,
                kvp => kvp.Value.Elapsed);
        }
    }

    private string GenerateProgressMessage(ProgressContext context)
    {
        var message = new StringBuilder();

        // Main progress bar
        var stepProgress = context.TotalSteps > 0 ? (double)context.CurrentStepNumber / context.TotalSteps * 100 : 0;
        var itemProgress = context.TotalItems > 0 ? (double)context.CurrentItemIndex / context.TotalItems * 100 : 0;

        message.AppendLine($"[{GenerateProgressBar((int)stepProgress)}] Step {context.CurrentStepNumber}/{context.TotalSteps}: {context.CurrentStep} ({stepProgress:F0}%)");
        message.AppendLine($"[{GenerateProgressBar((int)itemProgress)}] {context.CurrentItem} ({context.TotalItems} total) ({itemProgress:F0}%)");

        // Time estimates
        if (ShowTimeEstimates && context.ElapsedTime != TimeSpan.Zero && context.CurrentStepNumber > 0)
        {
            var avgTimePerStep = context.ElapsedTime.TotalMilliseconds / context.CurrentStepNumber;
            var remainingSteps = context.TotalSteps - context.CurrentStepNumber;
            var estimatedTimeRemaining = TimeSpan.FromMilliseconds(avgTimePerStep * remainingSteps);

            message.AppendLine($"Elapsed: {context.ElapsedTime.ToString(@"hh\:mm\:ss")} | ETA: {estimatedTimeRemaining.ToString(@"hh\:mm\:ss")}");
        }

        // Additional info
        if (!string.IsNullOrEmpty(context.AdditionalInfo))
        {
            message.AppendLine($"Info: {context.AdditionalInfo}");
        }

        // Performance metrics
        if (ShowPerformanceMetrics && context.ElapsedTime != TimeSpan.Zero && context.TotalItems > 0)
        {
            var itemsPerSecond = context.TotalItems / context.ElapsedTime.TotalSeconds;
            message.AppendLine($"Performance: {itemsPerSecond:F1} items/second");
        }

        return message.ToString();
    }

    private string GenerateProgressBar(int percentage)
    {
        const int totalWidth = 20;
        var filledWidth = (int)(percentage / 100.0 * totalWidth);
        var emptyWidth = totalWidth - filledWidth;

        return new string('█', filledWidth) + new string('░', emptyWidth);
    }

    /// <summary>
    /// Disposes the progress reporter.
    /// </summary>
    public void Dispose()
    {
        if (_disposed)
            return;

        try
        {
            _spinnerCts?.Cancel();
            _spinnerTask?.ContinueWith(_ => { }).Wait(TimeSpan.FromSeconds(1));
            _spinnerCts?.Dispose();
            _progressSemaphore?.Dispose();
            // IConsoleReporter doesn't implement IDisposable
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error disposing progress reporter");
        }

        _disposed = true;
    }

    /// <summary>
    /// Represents the current progress context.
    /// </summary>
    private class ProgressContext
    {
        public string CurrentStep { get; set; } = string.Empty;
        public int CurrentStepNumber { get; set; }
        public int TotalSteps { get; set; }
        public string CurrentItem { get; set; } = string.Empty;
        public int CurrentItemIndex { get; set; }
        public int TotalItems { get; set; }
        public string? AdditionalInfo { get; set; }
        public DateTime Timestamp { get; set; }
        public TimeSpan ElapsedTime { get; set; }
        public Dictionary<string, TimeSpan> StepTimings { get; set; } = new();
    }

    /// <summary>
    /// Disposable for empty operations.
    /// </summary>
    private class EmptyDisposable : IDisposable
    {
        public void Dispose() { }
    }

    /// <summary>
    /// Disposable for progress spinner operations.
    /// </summary>
    private class ProgressSpinnerDisposable : IDisposable
    {
        private readonly CancellationTokenSource _cts;
        private readonly Task _task;

        public ProgressSpinnerDisposable(CancellationTokenSource cts, Task task)
        {
            _cts = cts;
            _task = task;
        }

        public void Dispose()
        {
            try
            {
                _cts.Cancel();
                _task?.ContinueWith(_ => { }).Wait(TimeSpan.FromSeconds(1));
                _cts.Dispose();
            }
            catch
            {
                // Ignore disposal errors
            }
        }
    }
}

/// <summary>
/// Interface for enhanced progress reporting.
/// </summary>
public interface IProgressReporter : IDisposable
{
    /// <summary>
    /// Reports progress for the current analysis step.
    /// </summary>
    /// <param name="currentStep">The current step name.</param>
    /// <param name="totalSteps">The total number of steps.</param>
    /// <param name="currentItem">The current item being processed.</param>
    /// <param name="totalItems">The total number of items to process.</param>
    /// <param name="additionalInfo">Additional information about the current step.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the progress reporting operation.</returns>
    Task ReportProgressAsync(
        string currentStep,
        int totalSteps,
        string currentItem,
        int totalItems,
        string? additionalInfo = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Starts a progress spinner for long-running operations.
    /// </summary>
    /// <param name="message">The message to display with the spinner.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A disposable that stops the spinner when disposed.</returns>
    IDisposable StartProgressSpinner(string message, CancellationToken cancellationToken = default);

    /// <summary>
    /// Reports the start of an analysis phase.
    /// </summary>
    /// <param name="phaseName">The name of the phase.</param>
    /// <param name="totalItems">The total number of items in the phase.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the phase start reporting operation.</returns>
    Task ReportPhaseStartAsync(string phaseName, int totalItems, CancellationToken cancellationToken = default);

    /// <summary>
    /// Reports the completion of an analysis phase.
    /// </summary>
    /// <param name="phaseName">The name of the phase.</param>
    /// <param name="processedItems">The number of items processed.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the phase completion reporting operation.</returns>
    Task ReportPhaseCompleteAsync(string phaseName, int processedItems, CancellationToken cancellationToken = default);

    /// <summary>
    /// Reports the start of solution analysis.
    /// </summary>
    /// <param name="solutionPath">The path to the solution being analyzed.</param>
    /// <param name="projectCount">The number of projects in the solution.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the analysis start reporting operation.</returns>
    Task ReportAnalysisStartAsync(string solutionPath, int projectCount, CancellationToken cancellationToken = default);

    /// <summary>
    /// Reports the completion of solution analysis.
    /// </summary>
    /// <param name="analysis">The completed analysis results.</param>
    /// <param name="totalTime">The total time taken for analysis.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the analysis completion reporting operation.</returns>
    Task ReportAnalysisCompleteAsync(SolutionAnalysis analysis, TimeSpan totalTime, CancellationToken cancellationToken = default);

    /// <summary>
    /// Reports an error during analysis.
    /// </summary>
    /// <param name="message">The error message.</param>
    /// <param name="exception">Optional exception details.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the error reporting operation.</returns>
    Task ReportErrorAsync(string message, Exception? exception = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Reports a warning during analysis.
    /// </summary>
    /// <param name="message">The warning message.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the warning reporting operation.</returns>
    Task ReportWarningAsync(string message, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets or sets the minimum progress update interval.
    /// </summary>
    TimeSpan MinimumUpdateInterval { get; set; }

    /// <summary>
    /// Gets or sets whether to show time estimates.
    /// </summary>
    bool ShowTimeEstimates { get; set; }

    /// <summary>
    /// Gets or sets whether to show performance metrics.
    /// </summary>
    bool ShowPerformanceMetrics { get; set; }
}