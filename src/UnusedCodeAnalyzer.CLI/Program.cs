using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Serilog;
using UnusedCodeAnalyzer.Core.Services.Analysis;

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
                // TODO: Configure services when implementing remaining functionality
                // For now, just set up basic DI container
                services.AddSingleton<WorkspaceLoader>();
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
            logger.LogInformation("Unused Code Analyzer CLI starting up...");

            // TODO: Implement actual CLI logic when we have all services
            logger.LogInformation("Configuration and services loaded successfully");
            logger.LogInformation("Ready to analyze .NET solutions for unused code and files");

            return 0; // Success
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