using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Configuration;
using Microsoft.Extensions.Logging.Console;
using Microsoft.Extensions.Options;
using Serilog;
using Serilog.Events;
using Serilog.Formatting.Compact;
using Serilog.Formatting.Json;
using MSLogger = Microsoft.Extensions.Logging.ILogger;
using SerilogLogger = Serilog.ILogger;
using System.Text.Json;
using System.Collections.Concurrent;
using System.Diagnostics;
using MLogLevel = Microsoft.Extensions.Logging.LogLevel;

namespace UnusedCodeAnalyzer.Common.Logging;

/// <summary>
/// Extension methods for configuring logging providers.
/// </summary>
public static class LoggingExtensions
{
    /// <summary>
    /// Configures unused code analyzer logging with the specified configuration.
    /// </summary>
    /// <param name="loggerFactory">The logger factory to configure.</param>
    /// <param name="configuration">The logging configuration.</param>
    /// <param name="correlationId">Optional correlation ID for the logging session.</param>
    /// <returns>The configured logger factory.</returns>
    public static ILoggerFactory ConfigureUnusedCodeAnalyzerLogging(
        this ILoggerFactory loggerFactory,
        LoggingConfiguration configuration,
        string? correlationId = null)
    {
        if (configuration == null)
        {
            throw new ArgumentNullException(nameof(configuration));
        }

        // Configure console logging
        if (configuration.EnableConsoleLogging)
        {
            // Note: In a real implementation, this would use proper logging builder
            // For now, we'll skip this as it requires ILoggingBuilder
        }

        // Configure debug logging
        if (configuration.EnableDebugLogging)
        {
            // Note: In a real implementation, this would use proper logging builder
            // For now, we'll skip this as it requires ILoggingBuilder
        }

        // Configure Serilog for file logging and structured logging
        var serilogConfig = new LoggerConfiguration()
            .MinimumLevel.Is(LogLevelConverter.ConvertAnalysisLogLevelToSerilog(configuration.MinimumLevel))
            .Enrich.FromLogContext();

        // Add correlation ID enrichment if enabled
        if (configuration.IncludeCorrelationIds && !string.IsNullOrEmpty(correlationId))
        {
            serilogConfig.Enrich.WithProperty("CorrelationId", correlationId);
        }

        // Add file logging
        if (configuration.EnableFileLogging)
        {
            var logFilePath = configuration.EffectiveLogFilePath;

            // Ensure log directory exists
            var logDirectory = Path.GetDirectoryName(logFilePath);
            if (!string.IsNullOrEmpty(logDirectory))
            {
                Directory.CreateDirectory(logDirectory);
            }

            // Configure file sink based on output format
            switch (configuration.OutputFormat)
            {
                case LogOutputFormat.Structured:
                    serilogConfig.WriteTo.File(
                        new JsonFormatter(),
                        logFilePath,
                        rollingInterval: RollingInterval.Day,
                        fileSizeLimitBytes: configuration.MaxLogFileSizeBytes,
                        retainedFileCountLimit: configuration.MaxLogFiles);
                    break;

                case LogOutputFormat.Compact:
                    serilogConfig.WriteTo.File(
                        new CompactJsonFormatter(),
                        logFilePath,
                        rollingInterval: RollingInterval.Day,
                        fileSizeLimitBytes: configuration.MaxLogFileSizeBytes,
                        retainedFileCountLimit: configuration.MaxLogFiles);
                    break;

                default:
                    serilogConfig.WriteTo.File(
                        logFilePath,
                        rollingInterval: RollingInterval.Day,
                        fileSizeLimitBytes: configuration.MaxLogFileSizeBytes,
                        retainedFileCountLimit: configuration.MaxLogFiles,
                        outputTemplate: "[{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz}] [{Level:u3}] [{CorrelationId}] {SourceContext}: {Message:lj}{NewLine}{Exception}");
                    break;
            }
        }

        // Add console sink with appropriate formatter
        if (configuration.EnableConsoleLogging)
        {
            switch (configuration.OutputFormat)
            {
                case LogOutputFormat.Structured:
                    serilogConfig.WriteTo.Console(new JsonFormatter());
                    break;

                case LogOutputFormat.Compact:
                    serilogConfig.WriteTo.Console(new CompactJsonFormatter());
                    break;

                case LogOutputFormat.Verbose:
                    serilogConfig.WriteTo.Console(
                        outputTemplate: "[{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz}] [{Level:u3}] [{CorrelationId}] {SourceContext} {Properties}: {Message:lj}{NewLine}{Exception}");
                    break;

                default:
                    serilogConfig.WriteTo.Console(
                        outputTemplate: "[{Timestamp:HH:mm:ss}] [{Level:u3}] [{CorrelationId}] {Message:lj}{NewLine}{Exception}");
                    break;
            }
        }

        // Configure log filtering
        if (configuration.LogCategories.Any())
        {
            serilogConfig.Filter.ByIncludingOnly(logEvent =>
            {
                var category = logEvent.Properties.GetValueOrDefault("SourceContext")?.ToString()?.Trim('"');
                if (string.IsNullOrEmpty(category))
                    return true;

                var categoryMatch = configuration.LogCategories.Any(c =>
                    category.Contains(c, StringComparison.OrdinalIgnoreCase));

                return configuration.ExcludeCategories ? !categoryMatch : categoryMatch;
            });
        }

        // Create and configure Serilog logger
        var serilogLogger = serilogConfig.CreateLogger();

        // Register Serilog with Microsoft.Extensions.Logging
        loggerFactory.AddSerilog(serilogLogger, dispose: true);

        return loggerFactory;
    }

    /// <summary>
    /// Adds unused code analyzer logging to the service collection.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="loggingConfiguration">The logging configuration.</param>
    /// <param name="correlationId">Optional correlation ID for the logging session.</param>
    /// <returns>The service collection for method chaining.</returns>
    public static IServiceCollection AddUnusedCodeAnalyzerLogging(
        this IServiceCollection services,
        LoggingConfiguration loggingConfiguration,
        string? correlationId = null)
    {
        if (services == null)
            throw new ArgumentNullException(nameof(services));
        if (loggingConfiguration == null)
            throw new ArgumentNullException(nameof(loggingConfiguration));

        // Register logging configuration
        services.AddSingleton(loggingConfiguration);

        // Configure logging
        services.AddLogging(builder =>
        {
            builder.SetMinimumLevel(LogLevelConverter.ConvertAnalysisLogLevelToMicrosoft(loggingConfiguration.MinimumLevel));

            // Use our custom configuration method
            builder.ClearProviders();
            builder.AddProvider(new UnusedCodeAnalyzerLoggerProvider(loggingConfiguration, correlationId));
        });

        // Register correlation ID service
        if (loggingConfiguration.IncludeCorrelationIds)
        {
            services.AddSingleton<ICorrelationIdProvider>(new CorrelationIdProvider(correlationId));
        }

        return services;
    }

    /// <summary>
    /// Configures logging from app settings or configuration section.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configurationSection">The configuration section.</param>
    /// <param name="correlationId">Optional correlation ID for the logging session.</param>
    /// <returns>The service collection for method chaining.</returns>
    public static IServiceCollection AddUnusedCodeAnalyzerLogging(
        this IServiceCollection services,
        IConfigurationSection configurationSection,
        string? correlationId = null)
    {
        if (services == null)
            throw new ArgumentNullException(nameof(services));
        if (configurationSection == null)
            throw new ArgumentNullException(nameof(configurationSection));

        var loggingConfig = new LoggingConfiguration();
        configurationSection.Bind(loggingConfig);

        return services.AddUnusedCodeAnalyzerLogging(loggingConfig, correlationId);
    }

    /// <summary>
    /// Creates a logger with correlation ID enrichment.
    /// </summary>
    /// <param name="loggerFactory">The logger factory.</param>
    /// <param name="categoryName">The logger category name.</param>
    /// <param name="correlationId">Optional correlation ID.</param>
    /// <returns>The configured logger.</returns>
    public static MSLogger CreateLoggerWithCorrelation(
        this ILoggerFactory loggerFactory,
        string categoryName,
        string? correlationId = null)
    {
        var logger = loggerFactory.CreateLogger(categoryName);

        if (!string.IsNullOrEmpty(correlationId))
        {
            return new CorrelationIdLogger(logger, correlationId);
        }

        return logger;
    }

    /// <summary>
    /// Adds performance monitoring to the logger.
    /// </summary>
    /// <param name="logger">The logger to enhance.</param>
    /// <returns>A performance-enhanced logger.</returns>
    public static IPerformanceLogger WithPerformanceMonitoring(this MSLogger logger)
    {
        return new PerformanceLogger(logger);
    }
}

/// <summary>
/// Custom logger provider for unused code analyzer logging.
/// </summary>
internal class UnusedCodeAnalyzerLoggerProvider : ILoggerProvider
{
    private readonly LoggingConfiguration _configuration;
    private readonly string? _correlationId;
    private readonly ConcurrentDictionary<string, MSLogger> _loggers = new();

    public UnusedCodeAnalyzerLoggerProvider(LoggingConfiguration configuration, string? correlationId = null)
    {
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
        _correlationId = correlationId;
    }

    public MSLogger CreateLogger(string categoryName)
    {
        return _loggers.GetOrAdd(categoryName, name =>
        {
            var logger = new UnusedCodeAnalyzerLogger(name, _configuration, _correlationId);

            // Add correlation ID enrichment if enabled
            if (_configuration.IncludeCorrelationIds && !string.IsNullOrEmpty(_correlationId))
            {
                return new CorrelationIdLogger(logger, _correlationId);
            }

            return logger;
        });
    }

    public void Dispose()
    {
        _loggers.Clear();
    }
}

/// <summary>
/// Custom logger implementation for unused code analyzer.
/// </summary>
internal class UnusedCodeAnalyzerLogger : MSLogger
{
    private readonly string _categoryName;
    private readonly LoggingConfiguration _configuration;
    private readonly string? _correlationId;

    public UnusedCodeAnalyzerLogger(string categoryName, LoggingConfiguration configuration, string? correlationId = null)
    {
        _categoryName = categoryName;
        _configuration = configuration;
        _correlationId = correlationId;
    }

    public IDisposable? BeginScope<TState>(TState state) where TState : notnull
    {
        Dictionary<string, object>? properties = null;

        if (state is Dictionary<string, object> dictProperties)
        {
            properties = dictProperties;

            // Add correlation ID if available
            if (!string.IsNullOrEmpty(_correlationId) && !properties.ContainsKey("CorrelationId"))
            {
                properties["CorrelationId"] = _correlationId;
            }
        }

        return new LoggingScope(properties);
    }

    public bool IsEnabled(MLogLevel logLevel)
    {
        return logLevel >= LogLevelConverter.ConvertAnalysisLogLevelToMicrosoft(_configuration.MinimumLevel);
    }

    public void Log<TState>(MLogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
    {
        if (!IsEnabled(logLevel))
            return;

        var message = formatter(state, exception);

        // Enhance message with correlation ID if enabled
        if (_configuration.IncludeCorrelationIds && !string.IsNullOrEmpty(_correlationId))
        {
            message = $"[{_correlationId}] {message}";
        }

        // Log to appropriate sinks based on configuration
        // This is a simplified implementation - in reality, this would delegate to the configured providers
        Console.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [{logLevel}] {_categoryName}: {message}");

        if (exception != null)
        {
            Console.WriteLine($"Exception: {exception}");
        }
    }
}

/// <summary>
/// Logger that automatically adds correlation ID to all log entries.
/// </summary>
internal class CorrelationIdLogger : MSLogger
{
    private readonly MSLogger _innerLogger;
    private readonly string _correlationId;

    public CorrelationIdLogger(MSLogger innerLogger, string correlationId)
    {
        _innerLogger = innerLogger ?? throw new ArgumentNullException(nameof(innerLogger));
        _correlationId = correlationId ?? throw new ArgumentNullException(nameof(correlationId));
    }

    public IDisposable? BeginScope<TState>(TState state) where TState : notnull
    {
        return _innerLogger.BeginScope(state);
    }

    public bool IsEnabled(LogLevel logLevel)
    {
        return _innerLogger.IsEnabled(logLevel);
    }

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
    {
        var enhancedState = state;

        // Add correlation ID to state if it's a dictionary
        if (state is Dictionary<string, object> properties && !properties.ContainsKey("CorrelationId"))
        {
            properties = new Dictionary<string, object>(properties)
            {
                ["CorrelationId"] = _correlationId
            };
            enhancedState = (TState)(object)properties;
        }

        _innerLogger.Log(logLevel, eventId, enhancedState, exception, formatter);
    }
}

/// <summary>
/// Simple logging scope implementation.
/// </summary>
internal class LoggingScope : IDisposable
{
    private readonly Dictionary<string, object>? _properties;

    public LoggingScope(Dictionary<string, object>? properties)
    {
        _properties = properties;
        // In a real implementation, this would push the scope to an async-local context
    }

    public void Dispose()
    {
        // In a real implementation, this would pop the scope from the async-local context
    }
}

/// <summary>
/// Extension methods for log level conversion.
/// </summary>
public static class LogLevelConverter
{
    /// <summary>
    /// Converts AnalysisLogLevel to Microsoft.Extensions.Logging.LogLevel.
    /// </summary>
    /// <param name="level">The AnalysisLogLevel to convert.</param>
    /// <returns>The equivalent Microsoft.Extensions.Logging.LogLevel.</returns>
    public static MLogLevel ConvertAnalysisLogLevelToMicrosoft(AnalysisLogLevel level)
    {
        return level switch
        {
            AnalysisLogLevel.Trace => MLogLevel.Trace,
            AnalysisLogLevel.Debug => MLogLevel.Debug,
            AnalysisLogLevel.Information => MLogLevel.Information,
            AnalysisLogLevel.Warning => MLogLevel.Warning,
            AnalysisLogLevel.Error => MLogLevel.Error,
            AnalysisLogLevel.Critical => MLogLevel.Critical,
            AnalysisLogLevel.None => MLogLevel.None,
            _ => MLogLevel.Information
        };
    }

    /// <summary>
    /// Converts AnalysisLogLevel to Serilog.Events.LogEventLevel.
    /// </summary>
    /// <param name="level">The AnalysisLogLevel to convert.</param>
    /// <returns>The equivalent Serilog.Events.LogEventLevel.</returns>
    public static LogEventLevel ConvertAnalysisLogLevelToSerilog(AnalysisLogLevel level)
    {
        return level switch
        {
            AnalysisLogLevel.Trace => LogEventLevel.Verbose,
            AnalysisLogLevel.Debug => LogEventLevel.Debug,
            AnalysisLogLevel.Information => LogEventLevel.Information,
            AnalysisLogLevel.Warning => LogEventLevel.Warning,
            AnalysisLogLevel.Error => LogEventLevel.Error,
            AnalysisLogLevel.Critical => LogEventLevel.Fatal,
            AnalysisLogLevel.None => LogEventLevel.Fatal,
            _ => LogEventLevel.Information
        };
    }
}