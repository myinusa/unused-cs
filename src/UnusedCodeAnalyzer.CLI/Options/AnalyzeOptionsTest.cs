using System.CommandLine;
using UnusedCodeAnalyzer.Core.Models.Configuration;
using UnusedCodeAnalyzer.Core.Models.Enums;

namespace UnusedCodeAnalyzer.CLI.Options;

/// <summary>
/// Simple test class to verify AnalyzeOptions functionality.
/// </summary>
public static class AnalyzeOptionsTest
{
    /// <summary>
    /// Tests basic AnalyzeOptions creation and validation.
    /// </summary>
    public static void TestBasicFunctionality()
    {
        Console.WriteLine("Testing AnalyzeOptions basic functionality...");

        // Test default options
        var options = new AnalyzeOptions();
        Console.WriteLine($"Default options created successfully");
        Console.WriteLine($"  Verbose: {options.Verbose}");
        Console.WriteLine($"  Quiet: {options.Quiet}");
        Console.WriteLine($"  OutputFormat: {options.OutputFormat}");
        Console.WriteLine($"  ConfidenceThreshold: {options.ConfidenceThreshold}");
        Console.WriteLine($"  Parallel: {options.Parallel}");

        // Test validation
        var errors = options.Validate();
        Console.WriteLine($"  Validation errors: {errors.Count}");

        // Test conversion to AnalysisConfiguration
        var config = options.ToAnalysisConfiguration();
        Console.WriteLine($"  Converted to AnalysisConfiguration successfully");
        Console.WriteLine($"  Config.Output.PrimaryFormat: {config.Output.PrimaryFormat}");
        Console.WriteLine($"  Config.Performance.MaxDegreeOfParallelism: {config.Performance.MaxDegreeOfParallelism}");
        Console.WriteLine($"  Config.Options.MinimumConfidenceLevel: {config.Options.MinimumConfidenceLevel}");

        Console.WriteLine("Basic functionality test completed.\n");
    }

    /// <summary>
    /// Tests command line parsing.
    /// </summary>
    public static void TestCommandLineParsing()
    {
        Console.WriteLine("Testing command line parsing...");

        // Create test command
        var command = AnalyzeOptions.CreateAnalyzeCommand();
        Console.WriteLine($"  Command created: {command.Name}");

        // Test parsing simple arguments
        var testArgs = new[] { "MySolution.sln", "--verbose", "--format", "json", "--output", "report.json" };
        var parseResult = command.Parse(testArgs);

        Console.WriteLine($"  Parsed arguments successfully");
        Console.WriteLine($"  Solution: {parseResult.GetValueForArgument(command.Arguments[0])}");
        Console.WriteLine($"  Verbose: {parseResult.GetValueForOption(command.Options.OfType<Option<bool>>().First(o => o.Aliases.Contains("--verbose")))}");
        Console.WriteLine($"  Format: {parseResult.GetValueForOption(command.Options.OfType<Option<OutputFormat>>().First(o => o.Aliases.Contains("--format")))}");
        Console.WriteLine($"  Output: {parseResult.GetValueForOption(command.Options.OfType<Option<string?>>().First(o => o.Aliases.Contains("--output")))}");

        Console.WriteLine("Command line parsing test completed.\n");
    }

    /// <summary>
    /// Tests full parsing through AnalyzeOptions.Parse method.
    /// </summary>
    public static void TestFullParsing()
    {
        Console.WriteLine("Testing full parsing through AnalyzeOptions.Parse...");

        // Test parsing with various options
        var testArgs = new[]
        {
            "MySolution.sln",
            "--verbose",
            "--format", "json",
            "--output", "report.json",
            "--confidence-threshold", "high",
            "--parallel", "4",
            "--exclude-tests",
            "--cache",
            "--timeout", "600",
            "--debug"
        };

        var options = AnalyzeOptions.Parse(testArgs);

        if (options != null)
        {
            Console.WriteLine("  Parsed options successfully:");
            Console.WriteLine($"    SolutionPath: {options.SolutionPath}");
            Console.WriteLine($"    Verbose: {options.Verbose}");
            Console.WriteLine($"    OutputFormat: {options.OutputFormat}");
            Console.WriteLine($"    OutputPath: {options.OutputPath}");
            Console.WriteLine($"    ConfidenceThreshold: {options.ConfidenceThreshold}");
            Console.WriteLine($"    Parallel: {options.Parallel}");
            Console.WriteLine($"    ExcludeTestProjects: {options.ExcludeTestProjects}");
            Console.WriteLine($"    EnableCache: {options.EnableCache}");
            Console.WriteLine($"    TimeoutSeconds: {options.TimeoutSeconds}");
            Console.WriteLine($"    Debug: {options.Debug}");

            // Test validation
            var errors = options.Validate();
            Console.WriteLine($"    Validation errors: {errors.Count}");
            if (errors.Any())
            {
                Console.WriteLine("    Validation errors:");
                foreach (var error in errors.Take(3)) // Show first 3 errors
                {
                    Console.WriteLine($"      - {error}");
                }
            }
        }
        else
        {
            Console.WriteLine("  Failed to parse options");
        }

        Console.WriteLine("Full parsing test completed.\n");
    }

    /// <summary>
    /// Tests invalid scenarios and validation.
    /// </summary>
    public static void TestValidationScenarios()
    {
        Console.WriteLine("Testing validation scenarios...");

        // Test conflicting options
        var conflictingOptions = new AnalyzeOptions
        {
            Verbose = true,
            Quiet = true,
            SolutionPath = "nonexistent.sln"
        };

        var errors = conflictingOptions.Validate();
        Console.WriteLine($"  Conflicting options validation errors: {errors.Count}");
        foreach (var error in errors.Take(5)) // Show first 5 errors
        {
            Console.WriteLine($"    - {error}");
        }

        // Test valid scenario
        var validOptions = new AnalyzeOptions
        {
            SolutionPath = Directory.GetFiles(Directory.GetCurrentDirectory(), "*.sln").FirstOrDefault(),
            OutputFormat = OutputFormat.Json,
            OutputPath = "test-report.json",
            Verbose = false,
            Quiet = false,
            ConfidenceThreshold = ConfidenceLevel.Medium,
            Parallel = 2
        };

        var validErrors = validOptions.Validate();
        Console.WriteLine($"  Valid options validation errors: {validErrors.Count}");

        Console.WriteLine("Validation scenarios test completed.\n");
    }

    /// <summary>
    /// Runs all tests.
    /// </summary>
    public static void RunAllTests()
    {
        Console.WriteLine("=== AnalyzeOptions Test Suite ===\n");

        try
        {
            TestBasicFunctionality();
            TestCommandLineParsing();
            TestFullParsing();
            TestValidationScenarios();

            Console.WriteLine("=== All tests completed successfully! ===");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Test failed with exception: {ex.Message}");
            Console.WriteLine($"Stack trace: {ex.StackTrace}");
        }
    }
}