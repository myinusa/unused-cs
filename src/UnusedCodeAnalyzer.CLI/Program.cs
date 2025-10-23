using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Serilog;
using System.CommandLine;
using UnusedCodeAnalyzer.CLI.Commands;
using UnusedCodeAnalyzer.CLI.DependencyInjection;

namespace UnusedCodeAnalyzer.CLI;

/// <summary>
/// Main entry point for the Unused Code Analyzer CLI application.
/// </summary>
internal class Program
{
    /// <summary>
    /// Main entry point for the application.
    /// </summary>
    /// <param name="args">Command-line arguments.</param>
    /// <returns>Exit code from application execution.</returns>
    public static async Task<int> Main(string[] args)
    {
        // Configure logging
        Log.Logger = new LoggerConfiguration()
            .WriteTo.Console()
            .CreateLogger();

        var builder = Host.CreateDefaultBuilder(args)
            .UseSerilog()
            .ConfigureServices((context, services) =>
            {
                // Configure all Unused Code Analyzer services using our extension method
                services.AddUnusedCodeAnalyzer(context.Configuration);

                // Note: The implementation classes referenced in ServiceCollectionExtensions
                // (SolutionAnalyzer, ProjectAnalyzer, SymbolAnalyzer, etc.) will be implemented
                // in later tasks. For now, the DI container is ready to receive these implementations.

                // Existing services that are already implemented
                services.AddSingleton<ISemanticAnalyzer, SemanticAnalyzer>();
                services.AddSingleton<ISymbolDiscoveryService, SymbolDiscoveryService>();
                services.AddSingleton<IReferenceCache, ReferenceCache>();
                services.AddSingleton<IBatchProcessor, BatchProcessor>();
                services.AddSingleton<IDynamicAccessDetector, DynamicAccessDetector>();
            });

        var host = builder.Build();

        try
        {
            var logger = host.Services.GetRequiredService<ILogger<Program>>();
            logger.LogDebug("Unused Code Analyzer CLI starting up...");

            // Create root command
            var rootCommand = new RootCommand("A .NET CLI tool to analyze solutions and identify unused code and files")
            {
                // Add analyze command
                new AnalyzeCommand(host.Services)
            };

            // Add global options
            var versionOption = new Option<bool>(
                aliases: new[] { "--version", "-V" },
                description: "Show version information");

            rootCommand.AddGlobalOption(versionOption);

            // Set up version option handler
            rootCommand.SetHandler(context =>
            {
                if (context.ParseResult.GetValueForOption(versionOption))
                {
                    var version = typeof(Program).Assembly.GetName().Version?.ToString() ?? "Unknown";
                    context.Console.Out.WriteLine($"unused-cs version {version}");
                    context.ExitCode = 0;
                }
            });

            logger.LogDebug("Configuration and services loaded successfully");
            logger.LogDebug("Ready to analyze .NET solutions for unused code and files");

            // Execute the command
            return await rootCommand.InvokeAsync(args, host.Services);
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Application failed to start");
            return 1; // Error
        }
        finally
        {
            await host.StopAsync();
        }
    }
}