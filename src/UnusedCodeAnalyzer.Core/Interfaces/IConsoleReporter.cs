using UnusedCodeAnalyzer.Core.Models.Analysis;
using UnusedCodeAnalyzer.Core.Models.Configuration;

namespace UnusedCodeAnalyzer.Core.Interfaces;

/// <summary>
/// Interface for reporting analysis results to the console.
/// </summary>
public interface IConsoleReporter
{
    /// <summary>
    /// Reports analysis results to the console.
    /// </summary>
    /// <param name="analysis">The analysis results to report.</param>
    /// <param name="outputConfiguration">The output configuration.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the reporting operation.</returns>
    Task ReportToConsoleAsync(
        SolutionAnalysis analysis,
        OutputConfiguration outputConfiguration,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Reports progress during analysis.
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
    /// Reports a warning message to the console.
    /// </summary>
    /// <param name="message">The warning message.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the warning reporting operation.</returns>
    Task ReportWarningAsync(
        string message,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Reports an error message to the console.
    /// </summary>
    /// <param name="message">The error message.</param>
    /// <param name="exception">Optional exception details.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the error reporting operation.</returns>
    Task ReportErrorAsync(
        string message,
        Exception? exception = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Reports an informational message to the console.
    /// </summary>
    /// <param name="message">The informational message.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the info reporting operation.</returns>
    Task ReportInfoAsync(
        string message,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Reports a verbose message to the console (only shown in verbose mode).
    /// </summary>
    /// <param name="message">The verbose message.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the verbose reporting operation.</returns>
    Task ReportVerboseAsync(
        string message,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Reports detailed information about unused symbols.
    /// </summary>
    /// <param name="unusedSymbols">The collection of unused symbols to report.</param>
    /// <param name="outputConfiguration">The output configuration.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the detailed reporting operation.</returns>
    Task ReportUnusedSymbolsAsync(
        IEnumerable<UnusedSymbol> unusedSymbols,
        OutputConfiguration outputConfiguration,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Reports detailed information about unused files.
    /// </summary>
    /// <param name="unusedFiles">The collection of unused files to report.</param>
    /// <param name="outputConfiguration">The output configuration.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the detailed reporting operation.</returns>
    Task ReportUnusedFilesAsync(
        IEnumerable<UnusedFile> unusedFiles,
        OutputConfiguration outputConfiguration,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Reports analysis statistics and summary information.
    /// </summary>
    /// <param name="statistics">The analysis statistics to report.</param>
    /// <param name="outputConfiguration">The output configuration.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the statistics reporting operation.</returns>
    Task ReportStatisticsAsync(
        AnalysisStatistics statistics,
        OutputConfiguration outputConfiguration,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Reports analysis warnings.
    /// </summary>
    /// <param name="warnings">The warnings to report.</param>
    /// <param name="outputConfiguration">The output configuration.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the warnings reporting operation.</returns>
    Task ReportWarningsAsync(
        IEnumerable<AnalysisWarning> warnings,
        OutputConfiguration outputConfiguration,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Starts a progress spinner for long-running operations.
    /// </summary>
    /// <param name="message">The message to display with the spinner.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A disposable that stops the spinner when disposed.</returns>
    IDisposable StartProgressSpinner(
        string message,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets or sets the verbosity level for console output.
    /// </summary>
    ConsoleVerbosity Verbosity { get; set; }

    /// <summary>
    /// Gets or sets whether colors should be used in console output.
    /// </summary>
    bool UseColors { get; set; }

    /// <summary>
    /// Gets or sets the output writer for console output.
    /// </summary>
    TextWriter? OutputWriter { get; set; }

    /// <summary>
    /// Gets or sets the error writer for console output.
    /// </summary>
    TextWriter? ErrorWriter { get; set; }
}

/// <summary>
/// Represents verbosity levels for console output.
/// </summary>
public enum ConsoleVerbosity
{
    /// <summary>
    /// Minimal output, only errors and final results.
    /// </summary>
    Quiet,

    /// <summary>
    /// Normal output with progress and results.
    /// </summary>
    Normal,

    /// <summary>
    /// Detailed output with additional information.
    /// </summary>
    Detailed,

    /// <summary>
    /// Verbose output with all available information.
    /// </summary>
    Verbose
}