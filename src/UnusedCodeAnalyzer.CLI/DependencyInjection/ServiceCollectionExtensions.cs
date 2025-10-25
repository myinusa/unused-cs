using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using UnusedCodeAnalyzer.Common.Logging;
using UnusedCodeAnalyzer.Core.Interfaces;
using UnusedCodeAnalyzer.Core.Models.Configuration;
using UnusedCodeAnalyzer.Core.Services.Analysis;
using UnusedCodeAnalyzer.Core.Services.Caching;
using UnusedCodeAnalyzer.Core.Services.Configuration;
using UnusedCodeAnalyzer.Core.Services.Reporting;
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

        // Semantic Analysis Services
        services.AddScoped<ISemanticAnalyzer, SemanticAnalyzer>();
        services.AddScoped<ISymbolDiscoveryService, SymbolDiscoveryService>();
        services.AddScoped<IDynamicAccessDetector, DynamicAccessDetector>();

        // Configuration Services - Singleton for caching
        services.AddSingleton<IConfigurationLoader, ConfigurationLoader>();
        services.AddSingleton<IIgnoreRuleEngine, IgnoreRuleEngine>();

        // Output Services - Scoped per reporting operation
        services.AddScoped<IConsoleReporter, ConsoleReporter>();
        // Report generation services
        services.AddScoped<IReportGenerator, JsonReportGenerator>();
        services.AddScoped<JsonReportGenerator>();
        services.AddScoped<CsvReportGenerator>();
        services.AddScoped<XmlReportGenerator>();
        services.AddScoped<MarkdownReportGenerator>();

        // Performance Services - Singleton for consistent monitoring
        services.AddSingleton<ICacheManager, CacheManager>();

        // Simple mock implementation of IPerformanceMonitor
        services.AddSingleton<IPerformanceMonitor, MockPerformanceMonitor>();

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

        // Semantic Analysis Services
        services.AddScoped<ISemanticAnalyzer, SemanticAnalyzer>();
        services.AddScoped<ISymbolDiscoveryService, SymbolDiscoveryService>();
        services.AddScoped<IDynamicAccessDetector, DynamicAccessDetector>();

        // Configuration Services - Singleton for caching
        services.AddSingleton<IConfigurationLoader, ConfigurationLoader>();
        services.AddSingleton<IIgnoreRuleEngine, IgnoreRuleEngine>();

        // Output Services - Scoped per reporting operation
        services.AddScoped<IConsoleReporter, ConsoleReporter>();
        // Report generation services
        services.AddScoped<IReportGenerator, JsonReportGenerator>();
        services.AddScoped<JsonReportGenerator>();
        services.AddScoped<CsvReportGenerator>();
        services.AddScoped<XmlReportGenerator>();
        services.AddScoped<MarkdownReportGenerator>();

        // Performance Services - Singleton for consistent monitoring
        services.AddSingleton<ICacheManager, CacheManager>();

        // Simple mock implementation of IPerformanceMonitor
        services.AddSingleton<IPerformanceMonitor, MockPerformanceMonitor>();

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

/// <summary>
/// Simple mock implementation of IPerformanceMonitor for basic functionality.
/// </summary>
public class MockPerformanceMonitor : IPerformanceMonitor
{
    public bool IsEnabled { get; set; } = true;
    public TimeSpan MetricCollectionInterval { get; set; } = TimeSpan.FromSeconds(1);
    public event EventHandler<PerformanceThresholdExceededEventArgs>? ThresholdExceeded;

    public IDisposable StartOperation(string operationName, IDictionary<string, object>? metadata = null)
    {
        return new MockPerformanceOperation();
    }

    public void RecordMetric(string metricName, double value, string unit = "", IDictionary<string, object>? metadata = null)
    {
        // Mock implementation - does nothing
    }

    public void RecordCounter(string counterName, long increment = 1, IDictionary<string, object>? metadata = null)
    {
        // Mock implementation - does nothing
    }

    public void RecordMemoryUsage(string context)
    {
        // Mock implementation - does nothing
    }

    public IEnumerable<Core.Interfaces.PerformanceMetric> GetCurrentMetrics()
    {
        return Enumerable.Empty<Core.Interfaces.PerformanceMetric>();
    }

    public IEnumerable<Core.Interfaces.PerformanceMetric> GetMetricsForOperation(string operationName)
    {
        return Enumerable.Empty<Core.Interfaces.PerformanceMetric>();
    }

    public void ResetMetrics()
    {
        // Mock implementation - does nothing
    }

    public PerformanceStatisticsSummary GetStatisticsSummary()
    {
        return new PerformanceStatisticsSummary
        {
            TotalAnalysisTime = TimeSpan.Zero,
            PeakMemoryUsage = 0,
            AverageMemoryUsage = 0,
            AverageCpuUsage = 0,
            OperationsPerformed = 0,
            SymbolsPerSecond = 0,
            FilesPerSecond = 0,
            CacheHitRatio = 0
        };
    }

    public void StartAutomaticCollection()
    {
        // Mock implementation - does nothing
    }

    public void StopAutomaticCollection()
    {
        // Mock implementation - does nothing
    }

    private class MockPerformanceOperation : IDisposable
    {
        public void Dispose()
        {
            // Mock implementation - does nothing
        }
    }
}
