using System.CommandLine;
using UnusedCodeAnalyzer.Core.Models.Configuration;
using UnusedCodeAnalyzer.Core.Models.Enums;

namespace UnusedCodeAnalyzer.CLI.Options;

/// <summary>
/// Comprehensive CLI options for the analyze command.
/// </summary>
public class AnalyzeOptions
{
    #region Core Options

    /// <summary>
    /// Gets or sets the solution file path to analyze.
    /// </summary>
    public string? SolutionPath { get; set; }

    /// <summary>
    /// Gets or sets the configuration file path for ignore rules.
    /// </summary>
    public string? ConfigurationPath { get; set; }

    /// <summary>
    /// Gets or sets the output file path for analysis results.
    /// </summary>
    public string? OutputPath { get; set; }

    /// <summary>
    /// Gets or sets the output format for analysis results.
    /// </summary>
    public OutputFormat OutputFormat { get; set; } = OutputFormat.Console;

    #endregion

    #region Analysis Options

    /// <summary>
    /// Gets or sets whether to enable verbose output.
    /// </summary>
    public bool Verbose { get; set; } = false;

    /// <summary>
    /// Gets or sets whether to enable quiet mode (minimal output).
    /// </summary>
    public bool Quiet { get; set; } = false;

    /// <summary>
    /// Gets or sets whether to exclude test projects from analysis.
    /// </summary>
    public bool ExcludeTestProjects { get; set; } = true;

    /// <summary>
    /// Gets or sets the minimum confidence threshold for reporting unused symbols.
    /// </summary>
    public ConfidenceLevel ConfidenceThreshold { get; set; } = ConfidenceLevel.Medium;

    /// <summary>
    /// Gets or sets the parallel processing level.
    /// </summary>
    public int Parallel { get; set; } = Environment.ProcessorCount;

    /// <summary>
    /// Gets or sets whether to include private members in analysis.
    /// </summary>
    public bool IncludePrivateMembers { get; set; } = true;

    /// <summary>
    /// Gets or sets whether to include internal members in analysis.
    /// </summary>
    public bool IncludeInternalMembers { get; set; } = true;

    /// <summary>
    /// Gets or sets whether to analyze constructor methods.
    /// </summary>
    public bool AnalyzeConstructors { get; set; } = false;

    /// <summary>
    /// Gets or sets whether to enable strict mode for reporting.
    /// </summary>
    public bool StrictMode { get; set; } = false;

    #endregion

    #region Performance Options

    /// <summary>
    /// Gets or sets the cache directory path.
    /// </summary>
    public string? CacheDirectory { get; set; }

    /// <summary>
    /// Gets or sets whether to enable caching.
    /// </summary>
    public bool EnableCache { get; set; } = true;

    /// <summary>
    /// Gets or sets the analysis timeout in seconds.
    /// </summary>
    public int TimeoutSeconds { get; set; } = 300; // 5 minutes

    /// <summary>
    /// Gets or sets the batch size for processing files.
    /// </summary>
    public int BatchSize { get; set; } = 100;

    /// <summary>
    /// Gets or sets whether to use incremental analysis.
    /// </summary>
    public bool UseIncrementalAnalysis { get; set; } = false;

    #endregion

    #region Advanced Options

    /// <summary>
    /// Gets or sets the list of project patterns to include.
    /// </summary>
    public List<string> IncludeProjectPatterns { get; set; } = new();

    /// <summary>
    /// Gets or sets the list of project patterns to exclude.
    /// </summary>
    public List<string> ExcludeProjectPatterns { get; set; } = new();

    /// <summary>
    /// Gets or sets the list of file patterns to include.
    /// </summary>
    public List<string> IncludeFilePatterns { get; set; } = new();

    /// <summary>
    /// Gets or sets the list of file patterns to exclude.
    /// </summary>
    public List<string> ExcludeFilePatterns { get; set; } = new();

    /// <summary>
    /// Gets or sets whether to enable debug mode.
    /// </summary>
    public bool Debug { get; set; } = false;

    /// <summary>
    /// Gets or sets the log file path.
    /// </summary>
    public string? LogFilePath { get; set; }

    /// <summary>
    /// Gets or sets the threshold for failing when too much unused code is found.
    /// </summary>
    public int FailThreshold { get; set; } = -1; // -1 means no threshold

    /// <summary>
    /// Gets or sets whether to fail when the threshold is exceeded.
    /// </summary>
    public bool FailOnExcess { get; set; } = false;

    /// <summary>
    /// Gets or sets the memory threshold in MB.
    /// </summary>
    public long MemoryThresholdMb { get; set; } = 1024; // 1GB

    /// <summary>
    /// Gets or sets whether to include statistics in output.
    /// </summary>
    public bool IncludeStatistics { get; set; } = true;

    /// <summary>
    /// Gets or sets whether to include warnings in output.
    /// </summary>
    public bool IncludeWarnings { get; set; } = true;

    /// <summary>
    /// Gets or sets whether to include detailed analysis information.
    /// </summary>
    public bool IncludeDetails { get; set; } = true;

    /// <summary>
    /// Gets or sets whether to show progress during analysis.
    /// </summary>
    public bool ShowProgress { get; set; } = true;

    #endregion

    #region Validation

    /// <summary>
    /// Validates the analyze options.
    /// </summary>
    /// <returns>A list of validation errors, empty if valid.</returns>
    public List<string> Validate()
    {
        var errors = new List<string>();

        // Core options validation
        if (!string.IsNullOrWhiteSpace(SolutionPath) && !File.Exists(SolutionPath))
        {
            errors.Add($"Solution file does not exist: {SolutionPath}");
        }

        if (!string.IsNullOrWhiteSpace(ConfigurationPath) && !File.Exists(ConfigurationPath))
        {
            errors.Add($"Configuration file does not exist: {ConfigurationPath}");
        }

        // Output validation
        if (OutputFormat != OutputFormat.Console && string.IsNullOrWhiteSpace(OutputPath))
        {
            errors.Add("Output path must be specified for non-console output formats");
        }

        if (!string.IsNullOrWhiteSpace(OutputPath))
        {
            try
            {
                var directory = Path.GetDirectoryName(OutputPath);
                if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                {
                    errors.Add($"Output directory does not exist: {directory}");
                }
            }
            catch (Exception ex)
            {
                errors.Add($"Invalid output path: {ex.Message}");
            }
        }

        // Analysis options validation
        if (Verbose && Quiet)
        {
            errors.Add("Cannot have both verbose and quiet modes enabled");
        }

        if (!Enum.IsDefined(typeof(ConfidenceLevel), ConfidenceThreshold))
        {
            errors.Add($"Confidence threshold must be a valid ConfidenceLevel value: {ConfidenceThreshold}");
        }

        if (Parallel <= 0)
        {
            errors.Add("Parallel level must be positive");
        }

        if (Parallel > Environment.ProcessorCount * 2)
        {
            errors.Add($"Parallel level should not exceed {Environment.ProcessorCount * 2} (2x processor count)");
        }

        // Performance options validation
        if (TimeoutSeconds <= 0)
        {
            errors.Add("Timeout must be positive");
        }

        if (TimeoutSeconds > 3600) // 1 hour
        {
            errors.Add("Timeout should not exceed 1 hour (3600 seconds)");
        }

        if (BatchSize <= 0)
        {
            errors.Add("Batch size must be positive");
        }

        if (BatchSize > 1000)
        {
            errors.Add("Batch size should not exceed 1000 for performance reasons");
        }

        if (EnableCache && !string.IsNullOrWhiteSpace(CacheDirectory))
        {
            try
            {
                if (!Directory.Exists(CacheDirectory))
                {
                    Directory.CreateDirectory(CacheDirectory);
                }
            }
            catch (Exception ex)
            {
                errors.Add($"Cannot create cache directory: {ex.Message}");
            }
        }

        // Advanced options validation
        if (MemoryThresholdMb <= 0)
        {
            errors.Add("Memory threshold must be positive");
        }

        if (MemoryThresholdMb > 16384) // 16GB
        {
            errors.Add("Memory threshold should not exceed 16GB for practical reasons");
        }

        if (FailThreshold < -1)
        {
            errors.Add("Fail threshold must be -1 (disabled) or a non-negative number");
        }

        if (!string.IsNullOrWhiteSpace(LogFilePath))
        {
            try
            {
                var directory = Path.GetDirectoryName(LogFilePath);
                if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                {
                    errors.Add($"Log file directory does not exist: {directory}");
                }
            }
            catch (Exception ex)
            {
                errors.Add($"Invalid log file path: {ex.Message}");
            }
        }

        return errors;
    }

    /// <summary>
    /// Gets whether the analyze options are valid.
    /// </summary>
    public bool IsValid => !Validate().Any();

    #endregion

    #region Conversion to AnalysisConfiguration

    /// <summary>
    /// Converts CLI options to an AnalysisConfiguration instance.
    /// </summary>
    /// <returns>The corresponding AnalysisConfiguration.</returns>
    public AnalysisConfiguration ToAnalysisConfiguration()
    {
        var config = new AnalysisConfiguration();

        // Analysis options
        config.Options = new AnalysisOptions
        {
            IncludeTests = !ExcludeTestProjects,
            ExcludeTestProjects = ExcludeTestProjects,
            AnalyzeGeneratedCode = false,
            ExcludeGeneratedCode = true,
            IncludePrivateMembers = IncludePrivateMembers,
            IncludeInternalMembers = IncludeInternalMembers,
            AnalyzeConstructors = AnalyzeConstructors,
            AnalyzePropertyAccessors = true,
            AnalyzeEventHandlers = true,
            DetectReflectionUsage = true,
            DetectDependencyInjection = true,
            DetectSerializationUsage = true,
            AnalyzeConditionalCompilation = false,
            MaxFileSizeBytes = 1024 * 1024, // 1MB
            MaxLinesPerFile = 10000,
            MinimumConfidenceLevel = ConfidenceThreshold,
            StrictMode = StrictMode,
            MinimumAccessibility = Accessibility.Private
        };

        // Output configuration
        config.Output = new OutputConfiguration
        {
            PrimaryFormat = OutputFormat,
            OutputFilePath = OutputPath,
            IncludeStatistics = IncludeStatistics,
            IncludeWarnings = IncludeWarnings,
            IncludeDetails = IncludeDetails,
            GroupByProject = true,
            GroupByFile = false,
            SortByConfidence = true,
            SortBySymbolKind = false,
            ShowProgress = ShowProgress,
            Verbose = Verbose,
            Quiet = Quiet
        };

        // Performance configuration
        config.Performance = new PerformanceConfiguration
        {
            MaxDegreeOfParallelism = Parallel,
            MemoryThresholdMb = MemoryThresholdMb,
            EnableCaching = EnableCache,
            MaxCacheSize = 10000,
            CacheExpirationMinutes = 30,
            BatchSize = BatchSize,
            UseIncrementalAnalysis = UseIncrementalAnalysis,
            LazyProjectLoading = true,
            UseStreamingForLargeFiles = true,
            AnalysisTimeoutSeconds = TimeoutSeconds,
            MaxConcurrentFileOperations = 50,
            EnableMemoryMonitoring = true,
            EnableProfiling = Debug
        };

        return config;
    }

    #endregion

    #region System.CommandLine Integration

    /// <summary>
    /// Creates the System.CommandLine root command with all options.
    /// </summary>
    /// <returns>The configured root command.</returns>
    public static RootCommand CreateAnalyzeCommand()
    {
        var rootCommand = new RootCommand("Analyze a .NET solution for unused code and files")
        {
            // Core arguments and options
            new Argument<string?>("solution", "Solution file to analyze (default: current directory)")
            {
                Arity = ArgumentArity.ZeroOrOne
            }.AcceptLegalFilePaths(),

            new Option<string?>(
                new[] { "--config", "-c" },
                "Path to configuration file with ignore rules")
            {
                Arity = ArgumentArity.ZeroOrOne
            }.AcceptLegalFilePaths(),

            new Option<string?>(
                new[] { "--output", "-o" },
                "Output file path for analysis results")
            {
                Arity = ArgumentArity.ZeroOrOne
            }.AcceptLegalFilePaths(),

            new Option<OutputFormat>(
                new[] { "--format", "-f" },
                () => OutputFormat.Console,
                "Output format (console, json, csv, xml, markdown)"),

            // Analysis options
            new Option<bool>(
                new[] { "--verbose", "-v" },
                "Enable verbose output with detailed information"),

            new Option<bool>(
                new[] { "--quiet", "-q" },
                "Enable quiet mode with minimal output"),

            new Option<bool>(
                new[] { "--exclude-tests" },
                () => true,
                "Exclude test projects from analysis"),

            new Option<ConfidenceLevel>(
                new[] { "--confidence-threshold" },
                () => ConfidenceLevel.Medium,
                "Minimum confidence level for reporting (low, medium, high)"),

            new Option<int>(
                new[] { "--parallel", "-p" },
                () => Environment.ProcessorCount,
                "Number of parallel processing threads"),

            new Option<bool>(
                new[] { "--include-private" },
                () => true,
                "Include private members in analysis"),

            new Option<bool>(
                new[] { "--include-internal" },
                () => true,
                "Include internal members in analysis"),

            new Option<bool>(
                new[] { "--analyze-constructors" },
                "Analyze constructor methods for unused code"),

            new Option<bool>(
                new[] { "--strict" },
                "Enable strict mode for reporting"),

            // Performance options
            new Option<string?>(
                new[] { "--cache-dir" },
                "Directory for caching analysis results")
            {
                Arity = ArgumentArity.ZeroOrOne
            }.AcceptLegalFilePaths(),

            new Option<bool>(
                new[] { "--cache" },
                () => true,
                "Enable caching for faster subsequent analyses"),

            new Option<int>(
                new[] { "--timeout" },
                () => 300,
                "Analysis timeout in seconds"),

            new Option<int>(
                new[] { "--batch-size" },
                () => 100,
                "Batch size for processing files"),

            new Option<bool>(
                new[] { "--incremental" },
                "Use incremental analysis with cached results"),

            // Advanced options
            new Option<List<string>>(
                new[] { "--include-project" },
                "Include only projects matching the pattern (can be used multiple times)"),

            new Option<List<string>>(
                new[] { "--exclude-project" },
                "Exclude projects matching the pattern (can be used multiple times)"),

            new Option<List<string>>(
                new[] { "--include-file" },
                "Include only files matching the pattern (can be used multiple times)"),

            new Option<List<string>>(
                new[] { "--exclude-file" },
                "Exclude files matching the pattern (can be used multiple times)"),

            new Option<bool>(
                new[] { "--debug" },
                "Enable debug mode with detailed logging"),

            new Option<string?>(
                new[] { "--log-file" },
                "Path to log file for detailed analysis logs")
            {
                Arity = ArgumentArity.ZeroOrOne
            }.AcceptLegalFilePaths(),

            new Option<int>(
                new[] { "--fail-threshold" },
                () => -1,
                "Fail command if more than this number of unused items are found (-1 = disabled)"),

            new Option<bool>(
                new[] { "--fail-on-excess" },
                "Fail command when unused code exceeds threshold"),

            new Option<long>(
                new[] { "--memory-threshold" },
                () => 1024,
                "Memory usage threshold in MB"),

            new Option<bool>(
                new[] { "--no-stats" },
                "Do not include statistics in output"),

            new Option<bool>(
                new[] { "--no-warnings" },
                "Do not include warnings in output"),

            new Option<bool>(
                new[] { "--no-details" },
                "Do not include detailed analysis information"),

            new Option<bool>(
                new[] { "--no-progress" },
                "Do not show progress during analysis")
        };

        // Add examples from quickstart.md
        rootCommand.AddExample("analyze");
        rootCommand.AddExample("analyze MySolution.sln");
        rootCommand.AddExample("analyze MySolution.sln --output report.json --format json");
        rootCommand.AddExample("analyze MySolution.sln --verbose --exclude-tests");
        rootCommand.AddExample("analyze MySolution.sln --config custom-unusedignore");
        rootCommand.AddExample("analyze MySolution.sln --confidence-threshold high --fail-on-excess");

        return rootCommand;
    }

    /// <summary>
    /// Parses command line arguments and populates AnalyzeOptions.
    /// </summary>
    /// <param name="args">Command line arguments.</param>
    /// <returns>Parsed analyze options or null if parsing failed.</returns>
    public static AnalyzeOptions? Parse(string[] args)
    {
        var command = CreateAnalyzeCommand();

        try
        {
            var parseResult = command.Parse(args);
            var options = new AnalyzeOptions();

            // Core options
            options.SolutionPath = parseResult.GetValueForArgument(command.Arguments[0]) as string;
            options.ConfigurationPath = parseResult.GetValueForOption(command.Options.OfType<Option<string?>>().First(o => o.Aliases.Contains("--config")));
            options.OutputPath = parseResult.GetValueForOption(command.Options.OfType<Option<string?>>().First(o => o.Aliases.Contains("--output")));
            options.OutputFormat = parseResult.GetValueForOption(command.Options.OfType<Option<OutputFormat>>().First(o => o.Aliases.Contains("--format")));

            // Analysis options
            options.Verbose = parseResult.GetValueForOption(command.Options.OfType<Option<bool>>().First(o => o.Aliases.Contains("--verbose")));
            options.Quiet = parseResult.GetValueForOption(command.Options.OfType<Option<bool>>().First(o => o.Aliases.Contains("--quiet")));
            options.ExcludeTestProjects = parseResult.GetValueForOption(command.Options.OfType<Option<bool>>().First(o => o.Aliases.Contains("--exclude-tests")));
            options.ConfidenceThreshold = parseResult.GetValueForOption(command.Options.OfType<Option<ConfidenceLevel>>().First(o => o.Aliases.Contains("--confidence-threshold")));
            options.Parallel = parseResult.GetValueForOption(command.Options.OfType<Option<int>>().First(o => o.Aliases.Contains("--parallel")));
            options.IncludePrivateMembers = parseResult.GetValueForOption(command.Options.OfType<Option<bool>>().First(o => o.Aliases.Contains("--include-private")));
            options.IncludeInternalMembers = parseResult.GetValueForOption(command.Options.OfType<Option<bool>>().First(o => o.Aliases.Contains("--include-internal")));
            options.AnalyzeConstructors = parseResult.GetValueForOption(command.Options.OfType<Option<bool>>().First(o => o.Aliases.Contains("--analyze-constructors")));
            options.StrictMode = parseResult.GetValueForOption(command.Options.OfType<Option<bool>>().First(o => o.Aliases.Contains("--strict")));

            // Performance options
            options.CacheDirectory = parseResult.GetValueForOption(command.Options.OfType<Option<string?>>().First(o => o.Aliases.Contains("--cache-dir")));
            options.EnableCache = parseResult.GetValueForOption(command.Options.OfType<Option<bool>>().First(o => o.Aliases.Contains("--cache")));
            options.TimeoutSeconds = parseResult.GetValueForOption(command.Options.OfType<Option<int>>().First(o => o.Aliases.Contains("--timeout")));
            options.BatchSize = parseResult.GetValueForOption(command.Options.OfType<Option<int>>().First(o => o.Aliases.Contains("--batch-size")));
            options.UseIncrementalAnalysis = parseResult.GetValueForOption(command.Options.OfType<Option<bool>>().First(o => o.Aliases.Contains("--incremental")));

            // Advanced options
            options.IncludeProjectPatterns = parseResult.GetValueForOption(command.Options.OfType<Option<List<string>>>().First(o => o.Aliases.Contains("--include-project"))) ?? new List<string>();
            options.ExcludeProjectPatterns = parseResult.GetValueForOption(command.Options.OfType<Option<List<string>>>().First(o => o.Aliases.Contains("--exclude-project"))) ?? new List<string>();
            options.IncludeFilePatterns = parseResult.GetValueForOption(command.Options.OfType<Option<List<string>>>().First(o => o.Aliases.Contains("--include-file"))) ?? new List<string>();
            options.ExcludeFilePatterns = parseResult.GetValueForOption(command.Options.OfType<Option<List<string>>>().First(o => o.Aliases.Contains("--exclude-file"))) ?? new List<string>();
            options.Debug = parseResult.GetValueForOption(command.Options.OfType<Option<bool>>().First(o => o.Aliases.Contains("--debug")));
            options.LogFilePath = parseResult.GetValueForOption(command.Options.OfType<Option<string?>>().First(o => o.Aliases.Contains("--log-file")));
            options.FailThreshold = parseResult.GetValueForOption(command.Options.OfType<Option<int>>().First(o => o.Aliases.Contains("--fail-threshold")));
            options.FailOnExcess = parseResult.GetValueForOption(command.Options.OfType<Option<bool>>().First(o => o.Aliases.Contains("--fail-on-excess")));
            options.MemoryThresholdMb = parseResult.GetValueForOption(command.Options.OfType<Option<long>>().First(o => o.Aliases.Contains("--memory-threshold")));
            options.IncludeStatistics = !parseResult.GetValueForOption(command.Options.OfType<Option<bool>>().First(o => o.Aliases.Contains("--no-stats")));
            options.IncludeWarnings = !parseResult.GetValueForOption(command.Options.OfType<Option<bool>>().First(o => o.Aliases.Contains("--no-warnings")));
            options.IncludeDetails = !parseResult.GetValueForOption(command.Options.OfType<Option<bool>>().First(o => o.Aliases.Contains("--no-details")));
            options.ShowProgress = !parseResult.GetValueForOption(command.Options.OfType<Option<bool>>().First(o => o.Aliases.Contains("--no-progress")));

            return options;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Error parsing command line arguments: {ex.Message}");
            return null;
        }
    }

    #endregion
}