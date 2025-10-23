using System.CommandLine;
using System.CommandLine.Invocation;
using System.CommandLine.Parsing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using UnusedCodeAnalyzer.CLI.Adapters;
using UnusedCodeAnalyzer.CLI.Extensions;
using UnusedCodeAnalyzer.Core.Interfaces;
using UnusedCodeAnalyzer.Core.Models.Analysis;
using UnusedCodeAnalyzer.Core.Models.Configuration;
using UnusedCodeAnalyzer.Core.Models.Enums;

namespace UnusedCodeAnalyzer.CLI.Commands;

/// <summary>
/// CLI command handler for the 'analyze' command.
/// </summary>
public class AnalyzeCommand : Command
{
    /// <summary>
    /// Initializes a new instance of the <see cref="AnalyzeCommand"/> class.
    /// </summary>
    /// <param name="serviceProvider">The service provider for resolving dependencies.</param>
    public AnalyzeCommand(IServiceProvider serviceProvider) : base("analyze", "Analyze a .NET solution for unused code and files")
    {
        if (serviceProvider == null)
            throw new ArgumentNullException(nameof(serviceProvider));

        ServiceProvider = serviceProvider;

        // Define command options and arguments
        var solutionArgument = new Argument<string>(
            name: "solution-path",
            description: "Path to the .sln file to analyze. If not provided, searches current directory.")
        {
            Arity = ArgumentArity.ZeroOrOne
        };
        solutionArgument.SetDefaultValue(string.Empty);

        var verboseOption = new Option<bool>(
            aliases: new[] { "--verbose", "-v" },
            description: "Show detailed output including progress and verbose information");

        var quietOption = new Option<bool>(
            aliases: new[] { "--quiet", "-q" },
            description: "Minimal output, only errors and final results");

        var outputOption = new Option<string?>(
            aliases: new[] { "--output", "-o" },
            description: "Output file path for reports (required for non-console formats)");

        var formatOption = new Option<OutputFormat>(
            aliases: new[] { "--format", "-f" },
            description: "Output format for the analysis report",
            getDefaultValue: () => OutputFormat.Console)
        {
            ArgumentHelpName = "format"
        };

        var configOption = new Option<string?>(
            aliases: new[] { "--config", "-c" },
            description: "Path to configuration file (.unusedignore)")
        {
            ArgumentHelpName = "config-file"
        };

        var excludeTestsOption = new Option<bool>(
            aliases: new[] { "--exclude-tests" },
            description: "Exclude test projects from analysis");

        var excludeGeneratedOption = new Option<bool>(
            aliases: new[] { "--exclude-generated" },
            description: "Exclude generated code files from analysis");

        var confidenceOption = new Option<ConfidenceLevel>(
            aliases: new[] { "--confidence-threshold" },
            description: "Minimum confidence level for reporting unused items",
            getDefaultValue: () => ConfidenceLevel.Medium)
        {
            ArgumentHelpName = "level"
        };

        var parallelOption = new Option<int?>(
            aliases: new[] { "--parallel", "-p" },
            description: "Number of parallel analysis operations (default: CPU count)")
        {
            ArgumentHelpName = "count"
        };

        // Add arguments and options to the command
        AddArgument(solutionArgument);
        AddOption(verboseOption);
        AddOption(quietOption);
        AddOption(outputOption);
        AddOption(formatOption);
        AddOption(configOption);
        AddOption(excludeTestsOption);
        AddOption(excludeGeneratedOption);
        AddOption(confidenceOption);
        AddOption(parallelOption);

        // Set the command handler
        this.SetHandler(async context =>
        {
            var cancellationToken = context.GetCancellationToken();
            var console = context.Console;

            try
            {
                var exitCode = await ExecuteAnalyzeCommandAsync(
                    context.ParseResult,
                    console,
                    cancellationToken);
                context.ExitCode = exitCode;
            }
            catch (Exception ex)
            {
                var logger = ServiceProvider.GetRequiredService<ILogger<AnalyzeCommand>>();
                logger.LogError(ex, "Error executing analyze command");

                await console.Error.WriteLineAsync($"Error: {ex.Message}");
                context.ExitCode = 1;
            }
        });
    }

    /// <summary>
    /// Gets the service provider for resolving dependencies.
    /// </summary>
    public IServiceProvider ServiceProvider { get; }

    /// <summary>
    /// Executes the analyze command with the provided arguments and options.
    /// </summary>
    /// <param name="parseResult">The parsed command line arguments.</param>
    /// <param name="console">The console for output.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the command execution.</returns>
    private async Task<int> ExecuteAnalyzeCommandAsync(
        ParseResult parseResult,
        IConsole console,
        CancellationToken cancellationToken = default)
    {
        var exitCode = 0;
        var logger = ServiceProvider.GetRequiredService<ILogger<AnalyzeCommand>>();

        // Extract arguments and options
        var solutionPath = parseResult.GetValueForArgument(new Argument<string>("solution-path"));
        var verbose = parseResult.GetValueForOption(new Option<bool>("--verbose"));
        var quiet = parseResult.GetValueForOption(new Option<bool>("--quiet"));
        var outputPath = parseResult.GetValueForOption(new Option<string?>("--output"));
        var format = parseResult.GetValueForOption(new Option<OutputFormat>("--format"));
        var configPath = parseResult.GetValueForOption(new Option<string?>("--config"));
        var excludeTests = parseResult.GetValueForOption(new Option<bool>("--exclude-tests"));
        var excludeGenerated = parseResult.GetValueForOption(new Option<bool>("--exclude-generated"));
        var confidenceThreshold = parseResult.GetValueForOption(new Option<ConfidenceLevel>("--confidence-threshold"));
        var parallelCount = parseResult.GetValueForOption(new Option<int?>("--parallel"));

        // Validate conflicting options
        if (verbose && quiet)
        {
            await console.Error.WriteLineAsync("Error: Cannot specify both --verbose and --quiet options");
            return 1;
        }

        // Resolve solution path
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

        // Create analysis configuration
        var configuration = CreateAnalysisConfiguration(
            verbose, quiet, outputPath, format, configPath,
            excludeTests, excludeGenerated, confidenceThreshold, parallelCount);

        // Validate configuration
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
        var consoleReporter = ServiceProvider.GetRequiredService<IConsoleReporter>();
        consoleReporter.Verbosity = GetConsoleVerbosity(verbose, quiet);
        consoleReporter.OutputWriter = new StandardStreamWriterToTextWriterAdapter(console.Out);
        consoleReporter.ErrorWriter = new StandardStreamWriterToTextWriterAdapter(console.Error);

        try
        {
            // Report analysis start
            await consoleReporter.ReportInfoAsync(
                $"Analyzing solution: {Path.GetFileName(solutionPath)}",
                cancellationToken);

            // Get solution analyzer
            var solutionAnalyzer = ServiceProvider.GetRequiredService<ISolutionAnalyzer>();

            // Estimate analysis time
            var estimatedTime = await solutionAnalyzer.EstimateAnalysisTimeAsync(solutionPath, configuration, cancellationToken);
            if (!quiet)
            {
                await consoleReporter.ReportInfoAsync(
                    $"Estimated analysis time: {estimatedTime:mm\\:ss}",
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
                cancellationToken);

            logger.LogInformation(
                "Analysis completed. Found {UnusedFiles} unused files and {UnusedSymbols} unused symbols in {Duration}",
                analysis.Statistics.UnusedFiles,
                analysis.Statistics.UnusedSymbols,
                analysis.AnalysisDuration);
        }
        catch (OperationCanceledException)
        {
            await consoleReporter.ReportWarningAsync("Analysis was cancelled by user", cancellationToken);
            exitCode = 130; // Standard exit code for SIGINT
        }
        catch (Exception ex)
        {
            await consoleReporter.ReportErrorAsync("Analysis failed", ex, cancellationToken);
            exitCode = 1;
        }

        return exitCode;
    }

    /// <summary>
    /// Finds a solution file in the specified directory or its parents.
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
    /// Creates an analysis configuration from command line options.
    /// </summary>
    /// <param name="verbose">Whether verbose output is enabled.</param>
    /// <param name="quiet">Whether quiet mode is enabled.</param>
    /// <param name="outputPath">The output file path.</param>
    /// <param name="format">The output format.</param>
    /// <param name="configPath">The configuration file path.</param>
    /// <param name="excludeTests">Whether to exclude test projects.</param>
    /// <param name="excludeGenerated">Whether to exclude generated code.</param>
    /// <param name="confidenceThreshold">The confidence threshold.</param>
    /// <param name="parallelCount">The number of parallel operations.</param>
    /// <returns>A configured AnalysisConfiguration instance.</returns>
    private AnalysisConfiguration CreateAnalysisConfiguration(
        bool verbose,
        bool quiet,
        string? outputPath,
        OutputFormat format,
        string? configPath,
        bool excludeTests,
        bool excludeGenerated,
        ConfidenceLevel confidenceThreshold,
        int? parallelCount)
    {
        var configuration = AnalysisConfiguration.Default;

        // Configure output settings
        configuration.Output.PrimaryFormat = format;
        configuration.Output.OutputFilePath = outputPath;
        configuration.Output.Verbose = verbose;
        configuration.Output.Quiet = quiet;
        configuration.Output.ShowProgress = !quiet;

        // Configure analysis options
        configuration.Options.ExcludeTestProjects = excludeTests;
        configuration.Options.ExcludeGeneratedCode = excludeGenerated;
        configuration.Options.MinimumConfidenceLevel = confidenceThreshold;

        // Configure performance settings
        if (parallelCount.HasValue)
        {
            configuration.Performance.MaxDegreeOfParallelism = Math.Max(1, parallelCount.Value);
        }

        // Load configuration file if specified
        if (!string.IsNullOrWhiteSpace(configPath) && File.Exists(configPath))
        {
            // TODO: Load configuration file using IConfigurationLoader
            // For now, we'll note that this would be implemented
        }

        return configuration;
    }

    /// <summary>
    /// Converts command line verbosity options to ConsoleVerbosity enum.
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
    /// Performs analysis with progress reporting.
    /// </summary>
    /// <param name="solutionAnalyzer">The solution analyzer service.</param>
    /// <param name="consoleReporter">The console reporter for progress updates.</param>
    /// <param name="solutionPath">The solution file path.</param>
    /// <param name="configuration">The analysis configuration.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the analysis operation.</returns>
    private async Task<SolutionAnalysis> AnalyzeWithProgressAsync(
        ISolutionAnalyzer solutionAnalyzer,
        IConsoleReporter consoleReporter,
        string solutionPath,
        AnalysisConfiguration configuration,
        CancellationToken cancellationToken = default)
    {
        // Start progress spinner
        using var progressSpinner = consoleReporter.StartProgressSpinner(
            "Analyzing solution...",
            cancellationToken);

        try
        {
            // Validate solution
            await consoleReporter.ReportProgressAsync(
                "Validating solution", 4, solutionPath, 1,
                cancellationToken: cancellationToken);

            var validationErrors = await solutionAnalyzer.ValidateSolutionAsync(solutionPath, cancellationToken);
            if (validationErrors.Any())
            {
                await consoleReporter.ReportWarningAsync(
                    $"Solution validation warnings: {string.Join(", ", validationErrors)}",
                    cancellationToken);
            }

            // Load and analyze solution
            await consoleReporter.ReportProgressAsync(
                "Loading solution", 4, "Workspace", 2,
                cancellationToken: cancellationToken);

            var analysis = await solutionAnalyzer.AnalyzeSolutionAsync(
                solutionPath, configuration, cancellationToken);

            await consoleReporter.ReportProgressAsync(
                "Analysis complete", 4, "Results", 4,
                cancellationToken: cancellationToken);

            return analysis;
        }
        finally
        {
            // Progress spinner will be automatically disposed
        }
    }

    /// <summary>
    /// Reports analysis results using the console reporter.
    /// </summary>
    /// <param name="consoleReporter">The console reporter for output.</param>
    /// <param name="analysis">The analysis results.</param>
    /// <param name="outputConfiguration">The output configuration.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the reporting operation.</returns>
    private async Task ReportResultsAsync(
        IConsoleReporter consoleReporter,
        SolutionAnalysis analysis,
        OutputConfiguration outputConfiguration,
        CancellationToken cancellationToken = default)
    {
        // Report main results
        await consoleReporter.ReportToConsoleAsync(analysis, outputConfiguration, cancellationToken);

        // Report detailed information if requested
        if (outputConfiguration.Verbose && outputConfiguration.IncludeDetails)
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
        if (outputConfiguration.IncludeWarnings && analysis.Warnings.Any())
        {
            await consoleReporter.ReportWarningsAsync(
                analysis.Warnings,
                outputConfiguration,
                cancellationToken);
        }
    }
}
