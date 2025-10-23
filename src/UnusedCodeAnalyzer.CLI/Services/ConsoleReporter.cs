using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnusedCodeAnalyzer.Core.Interfaces;
using UnusedCodeAnalyzer.Core.Models.Analysis;
using UnusedCodeAnalyzer.Core.Models.Configuration;
using UnusedCodeAnalyzer.Core.Models.Enums;

namespace UnusedCodeAnalyzer.CLI.Services;

/// <summary>
/// Provides console output and progress reporting for the unused code analyzer.
/// </summary>
public class ConsoleReporter : IConsoleReporter
{
    private readonly object _lock = new();
    private readonly SemaphoreSlim _outputSemaphore = new(1, 1);
    private CancellationTokenSource? _spinnerCts;
    private Task? _spinnerTask;

    /// <inheritdoc />
    public ConsoleVerbosity Verbosity { get; set; } = ConsoleVerbosity.Normal;

    /// <inheritdoc />
    public bool UseColors { get; set; } = true;

    /// <inheritdoc />
    public TextWriter? OutputWriter { get; set; }

    /// <inheritdoc />
    public TextWriter? ErrorWriter { get; set; }

    public ConsoleReporter()
    {
        OutputWriter = Console.Out;
        ErrorWriter = Console.Error;
    }

    /// <inheritdoc />
    public async Task ReportToConsoleAsync(
        SolutionAnalysis analysis,
        OutputConfiguration outputConfiguration,
        CancellationToken cancellationToken = default)
    {
        await _outputSemaphore.WaitAsync(cancellationToken);
        try
        {
            SetVerbosityFromConfig(outputConfiguration);

            if (outputConfiguration.ShowProgress)
            {
                await WriteHeaderAsync(analysis, cancellationToken);
            }

            if (outputConfiguration.IncludeStatistics)
            {
                await WriteStatisticsAsync(analysis.Statistics, outputConfiguration, cancellationToken);
            }

            if (outputConfiguration.IncludeDetails)
            {
                await WriteDetailedResultsAsync(analysis, outputConfiguration, cancellationToken);
            }

            if (outputConfiguration.IncludeWarnings && analysis.Warnings.Any())
            {
                await WriteWarningsAsync(analysis.Warnings, outputConfiguration, cancellationToken);
            }

            await WriteSummaryAsync(analysis, cancellationToken);
        }
        finally
        {
            _outputSemaphore.Release();
        }
    }

    /// <inheritdoc />
    public async Task ReportProgressAsync(
        string currentStep,
        int totalSteps,
        string currentItem,
        int totalItems,
        string? additionalInfo = null,
        CancellationToken cancellationToken = default)
    {
        if (Verbosity == ConsoleVerbosity.Quiet) return;

        await _outputSemaphore.WaitAsync(cancellationToken);
        try
        {
            var progress = (int)((double)totalItems / Math.Max(totalItems, 1) * 100);
            var progressBar = GenerateProgressBar(progress);

            var message = new StringBuilder();
            message.AppendLine($"Step {currentStep} of {totalSteps}: {currentStep}");
            message.AppendLine($"Progress: {progressBar} {progress}%");
            message.AppendLine($"Processing: {currentItem} ({totalItems} total)");

            if (!string.IsNullOrWhiteSpace(additionalInfo))
            {
                message.AppendLine($"Info: {additionalInfo}");
            }

            await WriteLineAsync(message.ToString(), cancellationToken);
        }
        finally
        {
            _outputSemaphore.Release();
        }
    }

    /// <inheritdoc />
    public async Task ReportWarningAsync(string message, CancellationToken cancellationToken = default)
    {
        if (Verbosity == ConsoleVerbosity.Quiet) return;

        await _outputSemaphore.WaitAsync(cancellationToken);
        try
        {
            await WriteColoredLineAsync($"⚠️  Warning: {message}", ConsoleColor.Yellow, cancellationToken);
        }
        finally
        {
            _outputSemaphore.Release();
        }
    }

    /// <inheritdoc />
    public async Task ReportErrorAsync(string message, Exception? exception = null, CancellationToken cancellationToken = default)
    {
        await _outputSemaphore.WaitAsync(cancellationToken);
        try
        {
            await WriteColoredLineAsync($"❌ Error: {message}", ConsoleColor.Red, cancellationToken);

            if (exception != null && Verbosity == ConsoleVerbosity.Verbose)
            {
                await WriteLineAsync($"Exception details: {exception}", cancellationToken);
            }
        }
        finally
        {
            _outputSemaphore.Release();
        }
    }

    /// <inheritdoc />
    public async Task ReportInfoAsync(string message, CancellationToken cancellationToken = default)
    {
        if (Verbosity == ConsoleVerbosity.Quiet) return;

        await _outputSemaphore.WaitAsync(cancellationToken);
        try
        {
            await WriteLineAsync(message, cancellationToken);
        }
        finally
        {
            _outputSemaphore.Release();
        }
    }

    /// <inheritdoc />
    public async Task ReportVerboseAsync(string message, CancellationToken cancellationToken = default)
    {
        if (Verbosity != ConsoleVerbosity.Verbose) return;

        await _outputSemaphore.WaitAsync(cancellationToken);
        try
        {
            await WriteColoredLineAsync($"🔍 {message}", ConsoleColor.Gray, cancellationToken);
        }
        finally
        {
            _outputSemaphore.Release();
        }
    }

    /// <inheritdoc />
    public async Task ReportUnusedSymbolsAsync(
        IEnumerable<UnusedSymbol> unusedSymbols,
        OutputConfiguration outputConfiguration,
        CancellationToken cancellationToken = default)
    {
        if (!outputConfiguration.IncludeDetails || Verbosity == ConsoleVerbosity.Quiet) return;

        await _outputSemaphore.WaitAsync(cancellationToken);
        try
        {
            var symbols = unusedSymbols.ToList();
            if (!symbols.Any()) return;

            await WriteLineAsync("Unused Symbols:", cancellationToken);
            await WriteLineAsync(new string('=', 50), cancellationToken);

                      IEnumerable<IGrouping<string, UnusedSymbol>> groupedSymbols = outputConfiguration.GroupByProject
                ? symbols.GroupBy(s => Path.GetFileName(Path.GetDirectoryName(s.FilePath)))
                : new[] { symbols.GroupBy(s => "All Projects").First() };

            foreach (var group in groupedSymbols)
            {
                if (outputConfiguration.GroupByProject && !string.IsNullOrEmpty(group.Key))
                {
                    await WriteColoredLineAsync($"\n📁 {group.Key}:", ConsoleColor.Cyan, cancellationToken);
                }

                var sortedSymbols = SortSymbols(group, outputConfiguration);

                foreach (var symbol in sortedSymbols)
                {
                    await WriteUnusedSymbolAsync(symbol, cancellationToken);
                }
            }
        }
        finally
        {
            _outputSemaphore.Release();
        }
    }

    /// <inheritdoc />
    public async Task ReportUnusedFilesAsync(
        IEnumerable<UnusedFile> unusedFiles,
        OutputConfiguration outputConfiguration,
        CancellationToken cancellationToken = default)
    {
        if (!outputConfiguration.IncludeDetails || Verbosity == ConsoleVerbosity.Quiet) return;

        await _outputSemaphore.WaitAsync(cancellationToken);
        try
        {
            var files = unusedFiles.ToList();
            if (!files.Any()) return;

            await WriteLineAsync("\nUnused Files:", cancellationToken);
            await WriteLineAsync(new string('=', 50), cancellationToken);

            var sortedFiles = outputConfiguration.SortByConfidence
                ? files.OrderByDescending(f => f.Category == FileCategory.Generated ? 0 : 1)
                      .ThenByDescending(f => f.EstimatedLinesOfCode)
                : files.OrderByDescending(f => f.EstimatedLinesOfCode);

            foreach (var file in sortedFiles)
            {
                await WriteUnusedFileAsync(file, cancellationToken);
            }
        }
        finally
        {
            _outputSemaphore.Release();
        }
    }

    /// <inheritdoc />
    public async Task ReportStatisticsAsync(
        AnalysisStatistics statistics,
        OutputConfiguration outputConfiguration,
        CancellationToken cancellationToken = default)
    {
        if (!outputConfiguration.IncludeStatistics || Verbosity == ConsoleVerbosity.Quiet) return;

        await _outputSemaphore.WaitAsync(cancellationToken);
        try
        {
            await WriteStatisticsAsync(statistics, outputConfiguration, cancellationToken);
        }
        finally
        {
            _outputSemaphore.Release();
        }
    }

    /// <inheritdoc />
    public async Task ReportWarningsAsync(
        IEnumerable<AnalysisWarning> warnings,
        OutputConfiguration outputConfiguration,
        CancellationToken cancellationToken = default)
    {
        if (!outputConfiguration.IncludeWarnings || Verbosity == ConsoleVerbosity.Quiet) return;

        await _outputSemaphore.WaitAsync(cancellationToken);
        try
        {
            await WriteWarningsAsync(warnings.ToList(), outputConfiguration, cancellationToken);
        }
        finally
        {
            _outputSemaphore.Release();
        }
    }

    /// <inheritdoc />
    public IDisposable StartProgressSpinner(string message, CancellationToken cancellationToken = default)
    {
        if (Verbosity == ConsoleVerbosity.Quiet)
        {
            return new EmptyDisposable();
        }

        _spinnerCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var token = _spinnerCts.Token;

        _spinnerTask = Task.Run(async () =>
        {
            var spinner = new[] { '|', '/', '-', '\\' };
            var index = 0;

            while (!token.IsCancellationRequested)
            {
                await WriteAsync($"\r{message} {spinner[index]}", token);
                index = (index + 1) % spinner.Length;
                await Task.Delay(100, token);
            }

            // Clear the spinner line
            await WriteAsync("\r" + new string(' ', message.Length + 2) + "\r", token);
        }, token);

        return new ProgressSpinnerDisposable(_spinnerCts);
    }

    /// <inheritdoc />
    public async Task WriteSummaryAsync(SolutionAnalysis analysis, CancellationToken cancellationToken = default)
    {
        await _outputSemaphore.WaitAsync(cancellationToken);
        try
        {
            var unusedFilesCount = analysis.Projects.Sum(p => p.UnusedFiles.Count);
            var unusedSymbolsCount = analysis.Projects.Sum(p => p.UnusedSymbols.Count);

            await WriteLineAsync("\n" + new string('=', 60), cancellationToken);
            await WriteColoredLineAsync("Analysis Summary", ConsoleColor.Green, cancellationToken);
            await WriteLineAsync(new string('=', 60), cancellationToken);

            await WriteLineAsync($"Solution: {Path.GetFileName(analysis.SolutionPath)}", cancellationToken);
            await WriteLineAsync($"Projects Analyzed: {analysis.Projects.Count}", cancellationToken);
            await WriteLineAsync($"Analysis Duration: {analysis.AnalysisDuration.TotalSeconds:F1} seconds", cancellationToken);
            await WriteLineAsync($"Unused Files: {unusedFilesCount}", cancellationToken);
            await WriteLineAsync($"Unused Symbols: {unusedSymbolsCount}", cancellationToken);

            if (analysis.Statistics != null)
            {
                var totalFiles = analysis.Statistics.TotalFiles;
                var totalSymbols = analysis.Statistics.TotalSymbols;
                var fileUnusedPercentage = totalFiles > 0 ? (double)unusedFilesCount / totalFiles * 100 : 0;
                var symbolUnusedPercentage = totalSymbols > 0 ? (double)unusedSymbolsCount / totalSymbols * 100 : 0;

                await WriteLineAsync($"File Unused Rate: {fileUnusedPercentage:F1}% ({unusedFilesCount}/{totalFiles})", cancellationToken);
                await WriteLineAsync($"Symbol Unused Rate: {symbolUnusedPercentage:F1}% ({unusedSymbolsCount}/{totalSymbols})", cancellationToken);
            }

            // Recommendations
            if (unusedFilesCount > 0 || unusedSymbolsCount > 0)
            {
                await WriteLineAsync("\nRecommendations:", cancellationToken);

                if (unusedFilesCount > 0)
                {
                    await WriteColoredLineAsync($"• Consider removing {unusedFilesCount} unused file(s) to reduce codebase size", ConsoleColor.Yellow, cancellationToken);
                }

                if (unusedSymbolsCount > 0)
                {
                    await WriteColoredLineAsync($"• Review {unusedSymbolsCount} unused symbol(s) for potential removal", ConsoleColor.Yellow, cancellationToken);
                }

                var lowConfidenceSymbols = analysis.Projects.Sum(p =>
                    p.UnusedSymbols.Count(s => s.Confidence == ConfidenceLevel.Low));
                if (lowConfidenceSymbols > 0)
                {
                    await WriteColoredLineAsync($"• {lowConfidenceSymbols} symbols have low confidence - manual review recommended", ConsoleColor.Yellow, cancellationToken);
                }
            }
            else
            {
                await WriteColoredLineAsync("✅ No unused code found!", ConsoleColor.Green, cancellationToken);
            }

            if (Verbosity == ConsoleVerbosity.Verbose)
            {
                await WriteLineAsync("\nRun with --details for symbol-by-symbol breakdown", cancellationToken);
            }
        }
        finally
        {
            _outputSemaphore.Release();
        }
    }

    private async Task WriteHeaderAsync(SolutionAnalysis analysis, CancellationToken cancellationToken)
    {
        var solutionName = Path.GetFileNameWithoutExtension(analysis.SolutionPath);
        await WriteColoredLineAsync($"\nAnalyzing solution: {Path.GetFileName(analysis.SolutionPath)}", ConsoleColor.Cyan, cancellationToken);

        var totalFiles = analysis.Statistics?.TotalFiles ?? 0;
        await WriteLineAsync($"Found {analysis.Projects.Count} projects, {totalFiles} files", cancellationToken);
        await WriteLineAsync("", cancellationToken);
    }

    private async Task WriteStatisticsAsync(
        AnalysisStatistics statistics,
        OutputConfiguration outputConfiguration,
        CancellationToken cancellationToken)
    {
        await WriteLineAsync("\nSolution Analysis Results", cancellationToken);
        await WriteLineAsync("========================", cancellationToken);

        await WriteLineAsync($"Projects: {statistics.TotalProjects}", cancellationToken);
        await WriteLineAsync($"Files Analyzed: {statistics.TotalFiles}", cancellationToken);
        await WriteLineAsync($"Symbols Analyzed: {statistics.TotalSymbols}", cancellationToken);
        await WriteLineAsync($"Analysis Time: {statistics.TotalAnalysisTime.TotalSeconds:F1} seconds", cancellationToken);
    }

    private async Task WriteDetailedResultsAsync(
        SolutionAnalysis analysis,
        OutputConfiguration outputConfiguration,
        CancellationToken cancellationToken)
    {
        var allUnusedFiles = analysis.Projects.SelectMany(p => p.UnusedFiles).ToList();
        var allUnusedSymbols = analysis.Projects.SelectMany(p => p.UnusedSymbols).ToList();

        if (allUnusedFiles.Any())
        {
            await ReportUnusedFilesAsync(allUnusedFiles, outputConfiguration, cancellationToken);
        }

        if (allUnusedSymbols.Any())
        {
            await ReportUnusedSymbolsAsync(allUnusedSymbols, outputConfiguration, cancellationToken);
        }

        if (allUnusedFiles.Any() || allUnusedSymbols.Any())
        {
            await WriteProjectSummaryAsync(analysis, cancellationToken);
        }
    }

    private async Task WriteProjectSummaryAsync(SolutionAnalysis analysis, CancellationToken cancellationToken)
    {
        var projectSummaries = analysis.Projects
            .Where(p => p.UnusedFiles.Any() || p.UnusedSymbols.Any())
            .Select(p => new
            {
                Name = Path.GetFileNameWithoutExtension(p.ProjectPath),
                UnusedFiles = p.UnusedFiles.Count,
                UnusedSymbols = p.UnusedSymbols.Count,
                TotalUnused = p.UnusedFiles.Count + p.UnusedSymbols.Count
            })
            .OrderByDescending(p => p.TotalUnused)
            .ToList();

        if (projectSummaries.Any())
        {
            var topProject = projectSummaries.First();
            await WriteLineAsync($"\nMost Unused Project: {topProject.Name} ({topProject.TotalUnused} unused items)", cancellationToken);
        }
    }

    private async Task WriteUnusedSymbolAsync(UnusedSymbol symbol, CancellationToken cancellationToken)
    {
        var confidence = symbol.Confidence switch
        {
            ConfidenceLevel.High => "🔴",
            ConfidenceLevel.Medium => "🟡",
            ConfidenceLevel.Low => "🟠",
            _ => "⚪"
        };

        var kind = symbol.Kind switch
        {
            SymbolKind.Class => "class",
            SymbolKind.Method => "method",
            SymbolKind.Property => "property",
            SymbolKind.Field => "field",
            SymbolKind.Interface => "interface",
            SymbolKind.Enum => "enum",
            SymbolKind.Delegate => "delegate",
            SymbolKind.Event => "event",
            _ => symbol.Kind.ToString().ToLower()
        };

        var relativePath = Path.GetRelativePath(Directory.GetCurrentDirectory(), symbol.FilePath);
        var line = $"  {confidence} {kind} {symbol.SymbolName} ({relativePath}:{symbol.LineNumber})";

        if (symbol.Confidence == ConfidenceLevel.Low)
        {
            await WriteColoredLineAsync(line, ConsoleColor.Yellow, cancellationToken);
        }
        else
        {
            await WriteLineAsync(line, cancellationToken);
        }

        if (Verbosity == ConsoleVerbosity.Verbose && symbol.Attributes.Any())
        {
            await WriteColoredLineAsync($"    Attributes: {string.Join(", ", symbol.Attributes)}", ConsoleColor.Gray, cancellationToken);
        }
    }

    private async Task WriteUnusedFileAsync(UnusedFile file, CancellationToken cancellationToken)
    {
        var categoryIcon = file.Category switch
        {
            FileCategory.Generated => "🔧",
            FileCategory.Test => "🧪",
            FileCategory.Documentation => "📚",
            FileCategory.Configuration => "⚙️",
            _ => "📄"
        };

        var relativePath = Path.GetRelativePath(Directory.GetCurrentDirectory(), file.FilePath);
        var line = $"{categoryIcon} ├── {relativePath} ({file.EstimatedLinesOfCode} LOC)";

        await WriteLineAsync(line, cancellationToken);

        if (Verbosity == ConsoleVerbosity.Verbose)
        {
            await WriteColoredLineAsync($"    Category: {file.Category}, Size: {file.FileSize:N0} bytes", ConsoleColor.Gray, cancellationToken);
            await WriteColoredLineAsync($"    Last Modified: {file.LastModified:yyyy-MM-dd HH:mm}", ConsoleColor.Gray, cancellationToken);
        }
    }

    private async Task WriteWarningsAsync(
        List<AnalysisWarning> warnings,
        OutputConfiguration outputConfiguration,
        CancellationToken cancellationToken)
    {
        await WriteLineAsync("\nAnalysis Warnings:", cancellationToken);
        await WriteLineAsync("===================", cancellationToken);

        foreach (var warning in warnings)
        {
            var severityIcon = warning.Severity switch
            {
                WarningSeverity.Error => "❌",
                WarningSeverity.Warning => "⚠️",
                WarningSeverity.Info => "ℹ️",
                _ => "⚠️"
            };

            await WriteColoredLineAsync($"{severityIcon} {warning.Message}", ConsoleColor.Yellow, cancellationToken);
        }
    }

    private static List<UnusedSymbol> SortSymbols(IEnumerable<UnusedSymbol> symbols, OutputConfiguration config)
    {
        IOrderedEnumerable<UnusedSymbol> sorted = config.SortByConfidence
            ? symbols.OrderByDescending(s => s.Confidence)
            : symbols.OrderBy(s => s.SymbolName);

        if (config.SortBySymbolKind)
        {
            sorted = sorted.ThenBy(s => s.Kind);
        }
        else if (!config.SortByConfidence)
        {
            // Already sorted by SymbolName above
        }
        else
        {
            sorted = sorted.ThenBy(s => s.SymbolName);
        }

        return sorted.ToList();
    }

    private string GenerateProgressBar(int percentage)
    {
        var totalBars = 40;
        var filledBars = (int)(percentage / 100.0 * totalBars);
        var emptyBars = totalBars - filledBars;

        return new string('█', filledBars) + new string('░', emptyBars);
    }

    private void SetVerbosityFromConfig(OutputConfiguration config)
    {
        if (config.Quiet)
        {
            Verbosity = ConsoleVerbosity.Quiet;
        }
        else if (config.Verbose)
        {
            Verbosity = ConsoleVerbosity.Verbose;
        }
        else
        {
            Verbosity = ConsoleVerbosity.Normal;
        }
    }

    private async Task WriteLineAsync(string message, CancellationToken cancellationToken)
    {
        await WriteAsync(message + Environment.NewLine, cancellationToken);
    }

    private async Task WriteLineAsync(CancellationToken cancellationToken)
    {
        await WriteAsync(Environment.NewLine, cancellationToken);
    }

    private async Task WriteAsync(string message, CancellationToken cancellationToken)
    {
        await Task.Run(() =>
        {
            lock (_lock)
            {
                OutputWriter?.Write(message);
                OutputWriter?.Flush();
            }
        }, cancellationToken);
    }

    private async Task WriteColoredLineAsync(string message, ConsoleColor color, CancellationToken cancellationToken)
    {
        if (UseColors)
        {
            var originalColor = Console.ForegroundColor;
            try
            {
                Console.ForegroundColor = color;
                await WriteLineAsync(message, cancellationToken);
            }
            finally
            {
                Console.ForegroundColor = originalColor;
            }
        }
        else
        {
            await WriteLineAsync(message, cancellationToken);
        }
    }

    private class EmptyDisposable : IDisposable
    {
        public void Dispose() { }
    }

    private class ProgressSpinnerDisposable : IDisposable
    {
        private readonly CancellationTokenSource _cts;

        public ProgressSpinnerDisposable(CancellationTokenSource cts)
        {
            _cts = cts;
        }

        public void Dispose()
        {
            _cts?.Cancel();
            _cts?.Dispose();
        }
    }
}