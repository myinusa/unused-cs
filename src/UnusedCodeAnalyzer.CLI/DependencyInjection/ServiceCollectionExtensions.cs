using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using UnusedCodeAnalyzer.Core.Interfaces;
using UnusedCodeAnalyzer.Core.Models.Configuration;
using UnusedCodeAnalyzer.Core.Services.Analysis;
using UnusedCodeAnalyzer.Core.Services.Caching;
using UnusedCodeAnalyzer.Core.Services.Configuration;
using UnusedCodeAnalyzer.CLI.Services;

namespace UnusedCodeAnalyzer.CLI.DependencyInjection;

/// <summary>
/// Extension methods for configuring dependency injection for the Unused Code Analyzer CLI.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Adds and configures all Unused Code Analyzer services to the service collection.
    /// </summary>
    /// <param name="services">The service collection to add services to.</param>
    /// <param name="configuration">The application configuration.</param>
    /// <returns>The service collection for chaining.</returns>
    public static IServiceCollection AddUnusedCodeAnalyzer(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Register configuration
        services.Configure<AnalysisConfiguration>(configuration);

        // Register core services with appropriate lifetimes

        // Workspace Loader - Singleton as it manages heavy MSBuild workspace resources
        services.AddSingleton<IWorkspaceLoader, WorkspaceLoader>();

        // Core Analysis Services - Scoped per analysis operation
        services.AddScoped<ISolutionAnalyzer, SolutionAnalyzer>();
        services.AddScoped<IProjectAnalyzer, ProjectAnalyzer>();
        services.AddScoped<ISymbolAnalyzer, SymbolAnalyzer>();
        services.AddScoped<IFileAnalyzer, FileAnalyzer>();

        // Configuration Services - Singleton for caching
        services.AddSingleton<IConfigurationLoader, ConfigurationLoader>();
        services.AddSingleton<IIgnoreRuleEngine, IgnoreRuleEngine>();

        // Output Services - Scoped per reporting operation
        services.AddScoped<IConsoleReporter, ConsoleReporter>();
        // TODO: Implement report generation when available
        // services.AddScoped<IReportGenerator, ReportGenerator>();

        // Performance Services - Singleton for consistent monitoring
        // TODO: Implement these services
        // services.AddSingleton<ICacheManager, CacheManager>();
        // services.AddSingleton<IPerformanceMonitor, PerformanceMonitor>();

        // Add logging
        services.AddLogging(builder =>
        {
            builder.AddConsole();
            builder.SetMinimumLevel(LogLevel.Information);
        });

        return services;
    }

    /// <summary>
    /// Adds core Unused Code Analyzer services without configuration binding.
    /// Use this overload when configuration will be bound separately.
    /// </summary>
    /// <param name="services">The service collection to add services to.</param>
    /// <returns>The service collection for chaining.</returns>
    public static IServiceCollection AddUnusedCodeAnalyzerCore(this IServiceCollection services)
    {
        // Register core services with appropriate lifetimes

        // Workspace Loader - Singleton as it manages heavy MSBuild workspace resources
        services.AddSingleton<IWorkspaceLoader, WorkspaceLoader>();

        // Core Analysis Services - Scoped per analysis operation
        services.AddScoped<ISolutionAnalyzer, SolutionAnalyzer>();
        services.AddScoped<IProjectAnalyzer, ProjectAnalyzer>();
        services.AddScoped<ISymbolAnalyzer, SymbolAnalyzer>();
        services.AddScoped<IFileAnalyzer, FileAnalyzer>();

        // Configuration Services - Singleton for caching
        services.AddSingleton<IConfigurationLoader, ConfigurationLoader>();
        services.AddSingleton<IIgnoreRuleEngine, IgnoreRuleEngine>();

        // Output Services - Scoped per reporting operation
        services.AddScoped<IConsoleReporter, ConsoleReporter>();
        // TODO: Implement report generation when available
        // services.AddScoped<IReportGenerator, ReportGenerator>();

        // Performance Services - Singleton for consistent monitoring
        // TODO: Implement these services
        // services.AddSingleton<ICacheManager, CacheManager>();
        // services.AddSingleton<IPerformanceMonitor, PerformanceMonitor>();

        return services;
    }

    /// <summary>
    /// Configures options for the Unused Code Analyzer.
    /// </summary>
    /// <param name="services">The service collection to configure options for.</param>
    /// <param name="configuration">The application configuration.</param>
    /// <returns>The service collection for chaining.</returns>
    public static IServiceCollection ConfigureUnusedCodeAnalyzerOptions(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Configure main analysis configuration
        services.Configure<AnalysisConfiguration>(configuration);

        // Configure nested configurations for easier injection
        services.Configure<IgnoreConfiguration>(configuration.GetSection("IgnoreRules"));
        services.Configure<AnalysisOptions>(configuration.GetSection("Options"));
        services.Configure<OutputConfiguration>(configuration.GetSection("Output"));
        services.Configure<PerformanceConfiguration>(configuration.GetSection("Performance"));

        return services;
    }
}
