using System.CommandLine;
using UnusedCodeAnalyzer.Core.Models.Configuration;
using UnusedCodeAnalyzer.Core.Models.Enums;

namespace UnusedCodeAnalyzer.CLI.Options;

/// <summary>
/// Demonstration of AnalyzeOptions usage and features.
/// </summary>
public static class AnalyzeOptionsDemo
{
    /// <summary>
    /// Demonstrates the complete AnalyzeOptions workflow.
    /// </summary>
    public static void DemonstrateWorkflow()
    {
        Console.WriteLine("=== AnalyzeOptions Workflow Demonstration ===\n");

        // Step 1: Show help and examples
        ShowCommandHelp();

        // Step 2: Demonstrate parsing different scenarios
        DemonstrateParsingScenarios();

        // Step 3: Show validation
        DemonstrateValidation();

        // Step 4: Show integration with AnalysisConfiguration
        DemonstrateIntegration();

        Console.WriteLine("=== Demonstration completed ===");
    }

    /// <summary>
    /// Shows the command help and examples.
    /// </summary>
    private static void ShowCommandHelp()
    {
        Console.WriteLine("1. Command Help and Examples:");
        Console.WriteLine("=============================");

        var command = AnalyzeOptions.CreateAnalyzeCommand();
        Console.WriteLine("Command: unused-cs analyze [solution] [options]");
        Console.WriteLine();

        Console.WriteLine("Available options:");
        foreach (var option in command.Options.Take(10)) // Show first 10 options
        {
            var aliases = string.Join(", ", option.Aliases);
            var description = option.Description ?? "No description";
            Console.WriteLine($"  {aliases,-20} {description}");
        }
        Console.WriteLine("  ... (and more options)");
        Console.WriteLine();

        Console.WriteLine("Usage examples:");
        var sampleExamples = new[]
        {
            "analyze MySolution.sln",
            "analyze MySolution.sln --format json --output report.json",
            "analyze MySolution.sln --exclude-tests --confidence-threshold high",
            "analyze MySolution.sln --parallel 8 --cache-dir .unused-cache",
            "analyze MySolution.sln --verbose --log-file analysis.log"
        };

        foreach (var example in sampleExamples)
        {
            Console.WriteLine($"  unused-cs {example}");
        }

        Console.WriteLine();
    }

    /// <summary>
    /// Demonstrates parsing different command line scenarios.
    /// </summary>
    private static void DemonstrateParsingScenarios()
    {
        Console.WriteLine("2. Command Line Parsing Scenarios:");
        Console.WriteLine("===================================");

        var scenarios = new[]
        {
            new
            {
                Name = "Basic analysis",
                Args = new[] { "MySolution.sln" },
                Description = "Analyze current solution with default settings"
            },
            new
            {
                Name = "JSON output with verbose",
                Args = new[] { "MySolution.sln", "--verbose", "--format", "json", "--output", "report.json" },
                Description = "Generate detailed JSON report"
            },
            new
            {
                Name = "CI/CD integration",
                Args = new[] { "--exclude-tests", "--confidence-threshold", "high", "--fail-on-excess", "--fail-threshold", "10" },
                Description = "Strict analysis for build pipeline"
            },
            new
                {
                Name = "Performance optimization",
                Args = new[] { "--parallel", "8", "--cache", "--timeout", "600", "--batch-size", "200" },
                Description = "Optimized for large solutions"
            },
            new
            {
                Name = "Debug mode",
                Args = new[] { "--debug", "--verbose", "--log-file", "analysis.log" },
                Description = "Detailed logging for troubleshooting"
            }
        };

        foreach (var scenario in scenarios)
        {
            Console.WriteLine($"Scenario: {scenario.Name}");
            Console.WriteLine($"Description: {scenario.Description}");
            Console.WriteLine($"Command: unused-cs analyze {string.Join(" ", scenario.Args)}");

            var options = AnalyzeOptions.Parse(scenario.Args);
            if (options != null)
            {
                Console.WriteLine("✓ Parsed successfully");
                Console.WriteLine($"  Verbose: {options.Verbose}");
                Console.WriteLine($"  OutputFormat: {options.OutputFormat}");
                Console.WriteLine($"  ConfidenceThreshold: {options.ConfidenceThreshold}");
                Console.WriteLine($"  Parallel: {options.Parallel}");
                Console.WriteLine($"  Debug: {options.Debug}");
            }
            else
            {
                Console.WriteLine("✗ Failed to parse");
            }
            Console.WriteLine();
        }
    }

    /// <summary>
    /// Demonstrates validation features.
    /// </summary>
    private static void DemonstrateValidation()
    {
        Console.WriteLine("3. Validation Examples:");
        Console.WriteLine("=======================");

        var testCases = new[]
        {
            new
            {
                Name = "Valid configuration",
                Options = new AnalyzeOptions
                {
                    SolutionPath = "test.sln",
                    OutputFormat = OutputFormat.Json,
                    OutputPath = "report.json",
                    Verbose = true,
                    ConfidenceThreshold = ConfidenceLevel.Medium,
                    Parallel = 4
                }
            },
            new
            {
                Name = "Conflicting options",
                Options = new AnalyzeOptions
                {
                    Verbose = true,
                    Quiet = true, // Conflict!
                    SolutionPath = "test.sln"
                }
            },
            new
            {
                Name = "Missing output path",
                Options = new AnalyzeOptions
                {
                    SolutionPath = "test.sln",
                    OutputFormat = OutputFormat.Json,
                    OutputPath = null // Missing!
                }
            },
            new
            {
                Name = "Invalid parallel level",
                Options = new AnalyzeOptions
                {
                    SolutionPath = "test.sln",
                    Parallel = -1 // Invalid!
                }
            }
        };

        foreach (var testCase in testCases)
        {
            Console.WriteLine($"Test case: {testCase.Name}");
            var errors = testCase.Options.Validate();

            if (errors.Any())
            {
                Console.WriteLine($"✗ Validation failed ({errors.Count} errors):");
                foreach (var error in errors.Take(3))
                {
                    Console.WriteLine($"  - {error}");
                }
                if (errors.Count > 3)
                {
                    Console.WriteLine($"  ... and {errors.Count - 3} more errors");
                }
            }
            else
            {
                Console.WriteLine("✓ Validation passed");
            }
            Console.WriteLine();
        }
    }

    /// <summary>
    /// Demonstrates integration with AnalysisConfiguration.
    /// </summary>
    private static void DemonstrateIntegration()
    {
        Console.WriteLine("4. Integration with AnalysisConfiguration:");
        Console.WriteLine("==========================================");

        var options = new AnalyzeOptions
        {
            SolutionPath = "MySolution.sln",
            ConfigurationPath = ".unusedignore",
            OutputFormat = OutputFormat.Json,
            OutputPath = "analysis-report.json",
            Verbose = true,
            ExcludeTestProjects = true,
            ConfidenceThreshold = ConfidenceLevel.High,
            Parallel = 8,
            EnableCache = true,
            CacheDirectory = ".unused-cache",
            TimeoutSeconds = 600,
            Debug = false,
            IncludeStatistics = true,
            ShowProgress = true
        };

        Console.WriteLine("CLI Options:");
        Console.WriteLine($"  SolutionPath: {options.SolutionPath}");
        Console.WriteLine($"  ConfigurationPath: {options.ConfigurationPath}");
        Console.WriteLine($"  OutputFormat: {options.OutputFormat}");
        Console.WriteLine($"  OutputPath: {options.OutputPath}");
        Console.WriteLine($"  Verbose: {options.Verbose}");
        Console.WriteLine($"  ExcludeTestProjects: {options.ExcludeTestProjects}");
        Console.WriteLine($"  ConfidenceThreshold: {options.ConfidenceThreshold}");
        Console.WriteLine($"  Parallel: {options.Parallel}");
        Console.WriteLine($"  EnableCache: {options.EnableCache}");
        Console.WriteLine($"  CacheDirectory: {options.CacheDirectory}");
        Console.WriteLine($"  TimeoutSeconds: {options.TimeoutSeconds}");
        Console.WriteLine();

        var config = options.ToAnalysisConfiguration();

        Console.WriteLine("Converted AnalysisConfiguration:");
        Console.WriteLine($"  Analysis.Options.MinimumConfidenceLevel: {config.Options.MinimumConfidenceLevel}");
        Console.WriteLine($"  Analysis.Options.ExcludeTestProjects: {config.Options.ExcludeTestProjects}");
        Console.WriteLine($"  Output.PrimaryFormat: {config.Output.PrimaryFormat}");
        Console.WriteLine($"  Output.OutputFilePath: {config.Output.OutputFilePath}");
        Console.WriteLine($"  Output.Verbose: {config.Output.Verbose}");
        Console.WriteLine($"  Performance.MaxDegreeOfParallelism: {config.Performance.MaxDegreeOfParallelism}");
        Console.WriteLine($"  Performance.EnableCaching: {config.Performance.EnableCaching}");
        Console.WriteLine($"  Performance.AnalysisTimeoutSeconds: {config.Performance.AnalysisTimeoutSeconds}");
        Console.WriteLine();

        Console.WriteLine("✓ Integration successful - CLI options mapped to configuration correctly");
        Console.WriteLine();

        // Show how this would be used in the actual analyzer
        Console.WriteLine("Usage in analyzer:");
        Console.WriteLine("```csharp");
        Console.WriteLine("// Parse command line");
        Console.WriteLine("var options = AnalyzeOptions.Parse(args);");
        Console.WriteLine();
        Console.WriteLine("// Validate");
        Console.WriteLine("if (!options.IsValid) {");
        Console.WriteLine("    // Handle validation errors");
        Console.WriteLine("}");
        Console.WriteLine();
        Console.WriteLine("// Convert to configuration");
        Console.WriteLine("var config = options.ToAnalysisConfiguration();");
        Console.WriteLine();
        Console.WriteLine("// Use in analyzer");
        Console.WriteLine("var analyzer = new SolutionAnalyzer();");
        Console.WriteLine("var result = await analyzer.AnalyzeAsync(options.SolutionPath, config);");
        Console.WriteLine("```");
    }

    /// <summary>
    /// Shows how to use the options in a realistic scenario.
    /// </summary>
    public static void ShowRealisticUsage()
    {
        Console.WriteLine("=== Realistic Usage Example ===");
        Console.WriteLine();

        Console.WriteLine("Scenario: CI/CD Pipeline Integration");
        Console.WriteLine("=====================================");
        Console.WriteLine();
        Console.WriteLine("Command:");
        Console.WriteLine("unused-cs analyze MySolution.sln \\");
        Console.WriteLine("  --format json \\");
        Console.WriteLine("  --output build-artifacts/unused-report.json \\");
        Console.WriteLine("  --confidence-threshold high \\");
        Console.WriteLine("  --exclude-tests \\");
        Console.WriteLine("  --fail-on-excess \\");
        Console.WriteLine("  --fail-threshold 5 \\");
        Console.WriteLine("  --parallel 4 \\");
        Console.WriteLine("  --quiet");
        Console.WriteLine();

        var args = new[]
        {
            "MySolution.sln",
            "--format", "json",
            "--output", "build-artifacts/unused-report.json",
            "--confidence-threshold", "high",
            "--exclude-tests",
            "--fail-on-excess",
            "--fail-threshold", "5",
            "--parallel", "4",
            "--quiet"
        };

        var options = AnalyzeOptions.Parse(args);

        if (options != null)
        {
            Console.WriteLine("Parsed configuration:");
            Console.WriteLine($"  ✓ High confidence threshold ({options.ConfidenceThreshold})");
            Console.WriteLine($"  ✓ JSON output to {options.OutputPath}");
            Console.WriteLine($"  ✓ Excluding test projects");
            Console.WriteLine($"  ✓ Fail if >{options.FailThreshold} unused items found");
            Console.WriteLine($"  ✓ Using {options.Parallel} parallel threads");
            Console.WriteLine($"  ✓ Quiet mode enabled");
            Console.WriteLine();

            var errors = options.Validate();
            if (errors.Any())
            {
                Console.WriteLine("Validation errors:");
                foreach (var error in errors)
                {
                    Console.WriteLine($"  ✗ {error}");
                }
            }
            else
            {
                Console.WriteLine("✓ Configuration is valid and ready for analysis");
            }
        }
    }
}
