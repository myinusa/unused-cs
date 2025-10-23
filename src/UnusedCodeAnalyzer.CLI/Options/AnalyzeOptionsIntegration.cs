using System.CommandLine;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using UnusedCodeAnalyzer.CLI.Adapters;
using UnusedCodeAnalyzer.CLI.Commands;
using UnusedCodeAnalyzer.CLI.Extensions;
using UnusedCodeAnalyzer.Core.Interfaces;
using UnusedCodeAnalyzer.Core.Models.Analysis;
using UnusedCodeAnalyzer.Core.Models.Configuration;

namespace UnusedCodeAnalyzer.CLI.Options;

/// <summary>
/// Shows how to integrate AnalyzeOptions with the existing AnalyzeCommand.
/// </summary>
public class AnalyzeOptionsIntegration
{
    /// <summary>
    /// Creates an improved AnalyzeCommand using AnalyzeOptions.
    /// </summary>
    /// <param name="serviceProvider">The service provider.</param>
    /// <returns>An improved AnalyzeCommand instance.</returns>
    public Command CreateImprovedAnalyzeCommand(IServiceProvider serviceProvider)
    {
        var command = AnalyzeOptions.CreateAnalyzeCommand();

        command.SetHandler(async context =>
        {
            var cancellationToken = context.GetCancellationToken();
            var console = context.Console;

            try
            {
                // Parse command line arguments using our comprehensive options parser
                var args = context.ParseResult.Tokens
                    .Select(t => t.Value)
                    .ToArray();

                var options = AnalyzeOptions.Parse(args);
                if (options == null)
                {
                    await console.Error.WriteLineAsync("Failed to parse command line arguments");
                    context.ExitCode = 1;
                    return;
                }

                // Validate options
                var validationErrors = options.Validate();
                if (validationErrors.Any())
                {
                    await console.Error.WriteLineAsync("Validation errors:");
                    foreach (var error in validationErrors)
                    {
                        await console.Error.WriteLineAsync($"  - {error}");
                    }
                    context.ExitCode = 1;
                    return;
                }

                // Execute analysis using the parsed options
                var exitCode = await ExecuteAnalysisAsync(
                    options,
                    serviceProvider,
                    console,
                    cancellationToken);

                context.ExitCode = exitCode;
            }
            catch (Exception ex)
            {
                var logger = serviceProvider.GetRequiredService<ILogger<AnalyzeCommand>>();
                logger.LogError(ex, "Error executing analyze command");

                await console.Error.WriteLineAsync($"Error: {ex.Message}");
                context.ExitCode = 1;
            }
        });

        return command;
    }

    /// <summary>
    /// Executes the analysis using the parsed AnalyzeOptions.
    /// </summary>
    /// <param name="options">The parsed command line options.</param>
    /// <param name="serviceProvider">The service provider.</param>
    /// <param name="console">The console for output.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    private static async Task<int> ExecuteAnalysisAsync(
        AnalyzeOptions options,
        IServiceProvider serviceProvider,
        IConsole console,
        CancellationToken cancellationToken = default)
    {
        var exitCode = 0;
        var logger = serviceProvider.GetRequiredService<ILogger<AnalyzeOptionsIntegration>>();

        // Resolve solution path (same logic as original)
        var solutionPath = options.SolutionPath;
        if (string.IsNullOrWhiteSpace(solutionPath))
        {
            solutionPath = FindSolutionFile(Directory.GetCurrentDirectory());
            if (string.IsNullOrEmpty(solutionPath))
            {
                await console.Error.WriteLineAsync("Error: No solution file found. Please specify a solution path or run from a directory containing a .sln file.");
                return 1;
            }
        }

        solutionPath = Path.GetFullPath(solutionPath);

        if (!File.Exists(solutionPath))
        {
            await console.Error.WriteLineAsync($"Error: Solution file not found: {solutionPath}");
            return 1;
        }

        logger.LogInformation("Starting analysis of solution: {SolutionPath}", solutionPath);

        // Convert AnalyzeOptions to AnalysisConfiguration
        var configuration = options.ToAnalysisConfiguration();

        // Apply additional configuration from command line options that aren't in AnalysisConfiguration
        ApplyAdditionalConfiguration(options, configuration);

        // Validate final configuration
        var configErrors = configuration.Validate();
        if (configErrors.Any())
        {
            await console.Error.WriteLineAsync("Configuration errors:");
            foreach (var error in configErrors)
            {
                await console.Error.WriteLineAsync($"  - {error}");
            }
            return 1;
        }

        // Create and configure console reporter
        var consoleReporter = serviceProvider.GetRequiredService<IConsoleReporter>();
        consoleReporter.Verbosity = GetConsoleVerbosity(options.Verbose, options.Quiet);
        consoleReporter.OutputWriter = new StandardStreamWriterToTextWriterAdapter(console.Out);
        consoleReporter.ErrorWriter = new StandardStreamWriterToTextWriterAdapter(console.Error);

        try
        {
            // Report analysis start with enhanced information from AnalyzeOptions
            await consoleReporter.ReportInfoAsync(
                $"Analyzing solution: {Path.GetFileName(solutionPath)}",
                cancellationToken);

            if (options.Debug)
            {
                await consoleReporter.ReportInfoAsync(
                    $"Debug mode enabled - detailed logging will be saved to: {options.LogFilePath ?? "console"}",
                    cancellationToken);
            }

            if (options.EnableCache)
            {
                await consoleReporter.ReportInfoAsync(
                    $"Cache enabled: {options.CacheDirectory ?? "default location"}",
                    cancellationToken);
            }

            // Get solution analyzer
            var solutionAnalyzer = serviceProvider.GetRequiredService<ISolutionAnalyzer>();

            // Estimate analysis time
            var estimatedTime = await solutionAnalyzer.EstimateAnalysisTimeAsync(solutionPath, configuration, cancellationToken);
            if (!options.Quiet)
            {
                await consoleReporter.ReportInfoAsync(
                    $"Estimated analysis time: {estimatedTime:mm\\:ss} (using {options.Parallel} parallel threads)",
                    cancellationToken);
            }

            // Perform analysis with progress reporting
            var analysis = await AnalyzeWithProgressAsync(
                solutionAnalyzer,
                consoleReporter,
                solutionPath,
                configuration,
                cancellationToken);

            // Report results
            await ReportResultsAsync(
                consoleReporter,
                analysis,
                configuration.Output,
                options,
                cancellationToken);

            // Apply fail-on-excess logic if specified
            if (options.FailOnExcess && options.FailThreshold >= 0)
            {
                var totalUnused = analysis.Statistics.UnusedSymbols + analysis.Statistics.UnusedFiles;
                if (totalUnused > options.FailThreshold)
                {
                    await consoleReporter.ReportErrorAsync(
                        $"Analysis failed: Found {totalUnused} unused items, which exceeds the threshold of {options.FailThreshold}",
                        null, // No exception, just a failure condition
                        cancellationToken);
                    return 1;
                }
            }

            // Set exit code based on findings
            logger.LogInformation(
                "Analysis completed. Found {UnusedFiles} unused files and {UnusedSymbols} unused symbols in {Duration}",
                analysis.Statistics.UnusedFiles,
                analysis.Statistics.UnusedSymbols,
                analysis.AnalysisDuration);
        }
        catch (OperationCanceledException)
        {
            await consoleReporter.ReportWarningAsync("Analysis was cancelled by user", cancellationToken);
            exitCode = 130;
        }
        catch (Exception ex)
        {
            await consoleReporter.ReportErrorAsync("Analysis failed", ex, cancellationToken);
            exitCode = 1;
        }

        return exitCode;
    }

    /// <summary>
    /// Applies additional configuration from AnalyzeOptions that aren't in the base AnalysisConfiguration.
    /// </summary>
    /// <param name="options">The AnalyzeOptions instance.</param>
    /// <param name="configuration">The AnalysisConfiguration to modify.</param>
    private static void ApplyAdditionalConfiguration(AnalyzeOptions options, AnalysisConfiguration configuration)
    {
        // These are options that exist in AnalyzeOptions but not in the standard AnalysisConfiguration
        // They would need to be added to the configuration model or handled separately

        // For example:
        // configuration.DebugMode = options.Debug;
        // configuration.LogFilePath = options.LogFilePath;
        // configuration.FailThreshold = options.FailThreshold;
        // configuration.FailOnExcess = options.FailOnExcess;
        // configuration.IncludeProjectPatterns = options.IncludeProjectPatterns;
        // configuration.ExcludeProjectPatterns = options.ExcludeProjectPatterns;
        // configuration.IncludeFilePatterns = options.IncludeFilePatterns;
        // configuration.ExcludeFilePatterns = options.ExcludeFilePatterns;

        // For now, these would be additional properties that need to be added to the configuration classes
    }

    /// <summary>
    /// Finds a solution file in the specified directory or its parents (copied from original).
    /// </summary>
    /// <param name="directory">The directory to search in.</param>
    /// <returns>The path to the found solution file, or null if not found.</returns>
    private static string? FindSolutionFile(string directory)
    {
        var currentDir = new DirectoryInfo(directory);

        while (currentDir != null)
        {
            var solutionFiles = currentDir.GetFiles("*.sln");
            if (solutionFiles.Length > 0)
            {
                return solutionFiles[0].FullName;
            }

            currentDir = currentDir.Parent;
        }

        return null;
    }

    /// <summary>
    /// Converts command line verbosity options to ConsoleVerbosity enum (copied from original).
    /// </summary>
    /// <param name="verbose">Whether verbose output is enabled.</param>
    /// <param name="quiet">Whether quiet mode is enabled.</param>
    /// <returns>The corresponding ConsoleVerbosity value.</returns>
    private static ConsoleVerbosity GetConsoleVerbosity(bool verbose, bool quiet)
    {
        if (quiet) return ConsoleVerbosity.Quiet;
        if (verbose) return ConsoleVerbosity.Verbose;
        return ConsoleVerbosity.Normal;
    }

    /// <summary>
    /// Performs analysis with progress reporting (copied from original with enhancements).
    /// </summary>
    private static async Task<SolutionAnalysis> AnalyzeWithProgressAsync(
        ISolutionAnalyzer solutionAnalyzer,
        IConsoleReporter consoleReporter,
        string solutionPath,
        AnalysisConfiguration configuration,
        CancellationToken cancellationToken = default)
    {
        // Start progress spinner with enhanced information
        using var progressSpinner = consoleReporter.StartProgressSpinner(
            "Analyzing solution...",
            cancellationToken);

        try
        {
            // Validate solution
            await consoleReporter.ReportProgressAsync(
                "Validating solution", 5, solutionPath, 1,
                cancellationToken: cancellationToken);

            var validationErrors = await solutionAnalyzer.ValidateSolutionAsync(solutionPath, cancellationToken);
            if (validationErrors.Any())
            {
                await consoleReporter.ReportWarningAsync(
                    $"Solution validation warnings: {string.Join(", ", validationErrors)}",
                    cancellationToken);
            }

            // Load projects
            await consoleReporter.ReportProgressAsync(
                "Loading projects", 5, "Projects", 2,
                cancellationToken: cancellationToken);

            // Analyze files
            await consoleReporter.ReportProgressAsync(
                "Analyzing files", 5, "Files", 3,
                cancellationToken: cancellationToken);

            // Analyze symbols
            await consoleReporter.ReportProgressAsync(
                "Analyzing symbols", 5, "Symbols", 4,
                cancellationToken: cancellationToken);

            var analysis = await solutionAnalyzer.AnalyzeSolutionAsync(
                solutionPath, configuration, cancellationToken);

            await consoleReporter.ReportProgressAsync(
                "Analysis complete", 5, "Results", 5,
                cancellationToken: cancellationToken);

            return analysis;
        }
        finally
        {
            // Progress spinner will be automatically disposed
        }
    }

    /// <summary>
    /// Reports analysis results with enhanced information from AnalyzeOptions.
    /// </summary>
    private static async Task ReportResultsAsync(
        IConsoleReporter consoleReporter,
        SolutionAnalysis analysis,
        OutputConfiguration outputConfiguration,
        AnalyzeOptions options,
        CancellationToken cancellationToken = default)
    {
        // Report main results
        await consoleReporter.ReportToConsoleAsync(analysis, outputConfiguration, cancellationToken);

        // Report performance metrics if debug mode is enabled
        if (options.Debug)
        {
            await consoleReporter.ReportInfoAsync(
                $"Performance metrics: Analysis completed in {analysis.AnalysisDuration:mm\\:ss}",
                cancellationToken);

            if (analysis.Statistics.Performance != null)
            {
                await consoleReporter.ReportInfoAsync(
                    $"Memory usage: {analysis.Statistics.Performance.PeakMemoryUsage / 1024.0 / 1024.0:F1} MB peak",
                    cancellationToken);
                await consoleReporter.ReportInfoAsync(
                    $"Cache hit rate: {analysis.Statistics.Performance.CacheHitRatio:P1}",
                    cancellationToken);
            }
        }

        // Report detailed information if requested
        if (options.Verbose && options.IncludeDetails)
        {
            if (analysis.Statistics.UnusedSymbols > 0)
            {
                await consoleReporter.ReportUnusedSymbolsAsync(
                    analysis.Projects.SelectMany(p => p.UnusedSymbols),
                    outputConfiguration,
                    cancellationToken);
            }

            if (analysis.Statistics.UnusedFiles > 0)
            {
                await consoleReporter.ReportUnusedFilesAsync(
                    analysis.Projects.SelectMany(p => p.UnusedFiles),
                    outputConfiguration,
                    cancellationToken);
            }
        }

        // Report warnings if any
        if (options.IncludeWarnings && analysis.Warnings.Any())
        {
            await consoleReporter.ReportWarningsAsync(
                analysis.Warnings,
                outputConfiguration,
                cancellationToken);
        }

        // Report fail threshold information if applicable
        if (options.FailOnExcess && options.FailThreshold >= 0)
        {
            var totalUnused = analysis.Statistics.UnusedSymbols + analysis.Statistics.UnusedFiles;
            var status = totalUnused > options.FailThreshold ? "EXCEEDED" : "PASSED";
            await consoleReporter.ReportInfoAsync(
                $"Fail threshold check: {status} (found {totalUnused}, threshold {options.FailThreshold})",
                cancellationToken);
        }
    }
}
