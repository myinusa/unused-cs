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
using UnusedCodeAnalyzer.Core.Services.Reporting;

namespace UnusedCodeAnalyzer.CLI.Commands;

/// <summary>
/// CLI command handler for the 'analyze' command.
/// </summary>
public class AnalyzeCommand : Command
{
    private Argument<string> _solutionArgument;
    private Option<bool> _verboseOption;
    private Option<bool> _quietOption;
    private Option<string?> _outputOption;
    private Option<OutputFormat> _formatOption;
    private Option<string?> _configOption;
    private Option<bool> _excludeTestsOption;
    private Option<bool> _excludeGeneratedOption;
    private Option<ConfidenceLevel> _confidenceOption;
    private Option<int?> _parallelOption;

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
        _solutionArgument = new Argument<string>(
            name: "solution-path",
            description: "Path to the .sln file to analyze. If not provided, searches current directory.")
        {
            Arity = ArgumentArity.ZeroOrOne
        };
        _solutionArgument.SetDefaultValue(string.Empty);

        _verboseOption = new Option<bool>(
            aliases: new[] { "--verbose", "-v" },
            description: "Show detailed output including progress and verbose information");

        _quietOption = new Option<bool>(
            aliases: new[] { "--quiet", "-q" },
            description: "Minimal output, only errors and final results");

        _outputOption = new Option<string?>(
            aliases: new[] { "--output", "-o" },
            description: "Output file path for reports (required for non-console formats)");

        _formatOption = new Option<OutputFormat>(
            aliases: new[] { "--format", "-f" },
            description: "Output format for the analysis report",
            getDefaultValue: () => OutputFormat.Console)
        {
            ArgumentHelpName = "format"
        };

        _configOption = new Option<string?>(
            aliases: new[] { "--config", "-c" },
            description: "Path to configuration file (.unusedignore)")
        {
            ArgumentHelpName = "config-file"
        };

        _excludeTestsOption = new Option<bool>(
            aliases: new[] { "--exclude-tests" },
            description: "Exclude test projects from analysis");

        _excludeGeneratedOption = new Option<bool>(
            aliases: new[] { "--exclude-generated" },
            description: "Exclude generated code files from analysis");

        _confidenceOption = new Option<ConfidenceLevel>(
            aliases: new[] { "--confidence-threshold" },
            description: "Minimum confidence level for reporting unused items",
            getDefaultValue: () => ConfidenceLevel.Medium)
        {
            ArgumentHelpName = "level"
        };

        _parallelOption = new Option<int?>(
            aliases: new[] { "--parallel", "-p" },
            description: "Number of parallel analysis operations (default: CPU count)")
        {
            ArgumentHelpName = "count"
        };

        // Add arguments and options to the command
        AddArgument(_solutionArgument);
        AddOption(_verboseOption);
        AddOption(_quietOption);
        AddOption(_outputOption);
        AddOption(_formatOption);
        AddOption(_configOption);
        AddOption(_excludeTestsOption);
        AddOption(_excludeGeneratedOption);
        AddOption(_confidenceOption);
        AddOption(_parallelOption);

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
        var solutionPath = parseResult.GetValueForArgument(_solutionArgument);
        logger.LogInformation("DEBUG: Parsed solution path: '{SolutionPath}'", solutionPath);
        var verbose = parseResult.GetValueForOption(_verboseOption);
        var quiet = parseResult.GetValueForOption(_quietOption);
        var outputPath = parseResult.GetValueForOption(_outputOption);
        var format = parseResult.GetValueForOption(_formatOption);
        var configPath = parseResult.GetValueForOption(_configOption);
        var excludeTests = parseResult.GetValueForOption(_excludeTestsOption);
        var excludeGenerated = parseResult.GetValueForOption(_excludeGeneratedOption);
        var confidenceThreshold = parseResult.GetValueForOption(_confidenceOption);
        var parallelCount = parseResult.GetValueForOption(_parallelOption);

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

        // TODO: Temporarily disable validation to test solution path parsing
        // Validate configuration
        // var configErrors = configuration.Validate();
        // if (configErrors.Any())
        // {
        //     await console.Error.WriteLineAsync("Configuration errors:");
        //     foreach (var error in configErrors)
        //     {
        //         await console.Error.WriteLineAsync($"  - {error}");
        //     }
        //     return 1;
        // }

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
            logger.LogInformation("DEBUG: About to call ReportResultsAsync with format: {Format}, path: '{Path}'",
                configuration.Output.PrimaryFormat, configuration.Output.OutputFilePath);

            await ReportResultsAsync(
                consoleReporter,
                analysis,
                configuration.Output,
                logger,
                cancellationToken);

            logger.LogInformation("DEBUG: ReportResultsAsync completed successfully");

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
            logger.LogError(ex, "Analysis failed with exception: {ExceptionMessage}", ex.Message);
            await console.Error.WriteLineAsync($"❌ Analysis failed: {ex.Message}");
            if (verbose)
            {
                await console.Error.WriteLineAsync($"Exception details: {ex}");
            }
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
    /// <param name="logger">The logger instance.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the reporting operation.</returns>
    private async Task ReportResultsAsync(
        IConsoleReporter consoleReporter,
        SolutionAnalysis analysis,
        OutputConfiguration outputConfiguration,
        ILogger logger,
        CancellationToken cancellationToken = default)
    {
        // Generate output files for non-console formats first (to avoid console reporting issues)
        logger.LogInformation("DEBUG: Checking output conditions - Format: {Format}, OutputPath: '{Path}'",
            outputConfiguration.PrimaryFormat, outputConfiguration.OutputFilePath);

        if (outputConfiguration.PrimaryFormat != OutputFormat.Console &&
            !string.IsNullOrEmpty(outputConfiguration.OutputFilePath))
        {
            logger.LogInformation("DEBUG: Conditions met, generating output file...");
            logger.LogInformation("DEBUG: About to call GenerateOutputFileAsync...");
            await GenerateOutputFileAsync(analysis, outputConfiguration, logger, cancellationToken);
            logger.LogInformation("DEBUG: GenerateOutputFileAsync completed successfully");
        }
        else
        {
            logger.LogInformation("DEBUG: Output generation skipped - Format: {Format}, HasOutputPath: {HasPath}",
                outputConfiguration.PrimaryFormat, !string.IsNullOrEmpty(outputConfiguration.OutputFilePath));
        }

        // Only show console output if it's console format or if no file output is requested
        if (outputConfiguration.PrimaryFormat == OutputFormat.Console ||
            string.IsNullOrEmpty(outputConfiguration.OutputFilePath))
        {
            // Report main results
            logger.LogInformation("DEBUG: Starting console reporting...");
            logger.LogInformation("DEBUG: About to call ReportToConsoleAsync...");
            await consoleReporter.ReportToConsoleAsync(analysis, outputConfiguration, cancellationToken);
            logger.LogInformation("DEBUG: Console reporting completed.");

            // Report detailed information if requested (simplified to avoid hanging)
            if (outputConfiguration.Verbose && outputConfiguration.IncludeDetails)
            {
                if (analysis.Statistics.UnusedSymbols > 0)
                {
                    var unusedSymbols = analysis.Projects.SelectMany(p => p.UnusedSymbols).Take(10).ToList();
                    await consoleReporter.ReportWarningAsync($"\n📋 Found {analysis.Statistics.UnusedSymbols} unused symbols (showing first 10):", cancellationToken);
                    foreach (var symbol in unusedSymbols)
                    {
                        await consoleReporter.ReportWarningAsync($"  • {symbol.SymbolName} ({symbol.Kind}) in {symbol.FilePath}:{symbol.LineNumber}", cancellationToken);
                    }
                    if (analysis.Statistics.UnusedSymbols > 10)
                    {
                        await consoleReporter.ReportWarningAsync($"  ... and {analysis.Statistics.UnusedSymbols - 10} more symbols", cancellationToken);
                    }
                }

                if (analysis.Statistics.UnusedFiles > 0)
                {
                    var unusedFiles = analysis.Projects.SelectMany(p => p.UnusedFiles).Take(10).ToList();
                    await consoleReporter.ReportWarningAsync($"\n📁 Found {analysis.Statistics.UnusedFiles} unused files (showing first 10):", cancellationToken);
                    foreach (var file in unusedFiles)
                    {
                        await consoleReporter.ReportWarningAsync($"  • {file.RelativePath} ({file.FileSize:N0} bytes)", cancellationToken);
                    }
                    if (analysis.Statistics.UnusedFiles > 10)
                    {
                        await consoleReporter.ReportWarningAsync($"  ... and {analysis.Statistics.UnusedFiles - 10} more files", cancellationToken);
                    }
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

    /// <summary>
    /// Generates output files for non-console formats.
    /// </summary>
    private async Task GenerateOutputFileAsync(
        SolutionAnalysis analysis,
        OutputConfiguration outputConfiguration,
        ILogger logger,
        CancellationToken cancellationToken = default)
    {
        try
        {
            logger.LogInformation("DEBUG: GenerateOutputFileAsync started for format: {Format}", outputConfiguration.PrimaryFormat);

            IReportGenerator? reportGenerator = outputConfiguration.PrimaryFormat switch
            {
                OutputFormat.Json => ServiceProvider.GetRequiredService<JsonReportGenerator>(),
                OutputFormat.Csv => ServiceProvider.GetRequiredService<CsvReportGenerator>(),
                OutputFormat.Xml => ServiceProvider.GetRequiredService<XmlReportGenerator>(),
                OutputFormat.Markdown => ServiceProvider.GetRequiredService<MarkdownReportGenerator>(),
                _ => null
            };

            logger.LogInformation("DEBUG: Report generator resolved: {GeneratorType}", reportGenerator?.GetType().Name ?? "null");

            if (reportGenerator != null)
            {
                logger.LogInformation("DEBUG: About to call GenerateReportAsync...");
                var reportContent = await reportGenerator.GenerateReportAsync(
                    analysis,
                    outputConfiguration,
                    outputConfiguration.PrimaryFormat,
                    cancellationToken);
                logger.LogInformation("DEBUG: GenerateReportAsync completed, content length: {Length}", reportContent?.Length ?? 0);

                if (!string.IsNullOrEmpty(reportContent))
                {
                    logger.LogInformation("DEBUG: About to write file to: {Path}", outputConfiguration.OutputFilePath);
                    await File.WriteAllTextAsync(outputConfiguration.OutputFilePath!, reportContent, cancellationToken);
                    logger.LogInformation("Report generated successfully: {OutputPath}", outputConfiguration.OutputFilePath);
                }
                else
                {
                    logger.LogWarning("Report generation returned empty content for format: {Format}", outputConfiguration.PrimaryFormat);
                }
            }
            else
            {
                logger.LogError("No report generator found for format: {Format}", outputConfiguration.PrimaryFormat);
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to generate output file: {OutputPath}", outputConfiguration.OutputFilePath);
            throw;
        }
    }
}
