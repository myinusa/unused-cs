namespace UnusedCodeAnalyzer.Common.Logging;

/// <summary>
/// Represents configuration for logging infrastructure.
/// </summary>
public class LoggingConfiguration
{
    /// <summary>
    /// Gets or sets the minimum log level.
    /// </summary>
    public AnalysisLogLevel MinimumLevel { get; set; } = AnalysisLogLevel.Information;

    /// <summary>
    /// Gets or sets whether to enable console logging.
    /// </summary>
    public bool EnableConsoleLogging { get; set; } = true;

    /// <summary>
    /// Gets or sets whether to enable file logging.
    /// </summary>
    public bool EnableFileLogging { get; set; } = false;

    /// <summary>
    /// Gets or sets whether to enable debug logging.
    /// </summary>
    public bool EnableDebugLogging { get; set; } = false;

    /// <summary>
    /// Gets or sets whether to enable structured logging (JSON format).
    /// </summary>
    public bool EnableStructuredLogging { get; set; } = false;

    /// <summary>
    /// Gets or sets whether to enable performance logging.
    /// </summary>
    public bool EnablePerformanceLogging { get; set; } = false;

    /// <summary>
    /// Gets or sets the file path for log files.
    /// </summary>
    public string? LogFilePath { get; set; }

    /// <summary>
    /// Gets or sets the maximum file size for log files in MB.
    /// </summary>
    public int MaxLogFileSizeMb { get; set; } = 100;

    /// <summary>
    /// Gets or sets the maximum number of log files to retain.
    /// </summary>
    public int MaxLogFiles { get; set; } = 10;

    /// <summary>
    /// Gets or sets whether to include correlation IDs in logs.
    /// </summary>
    public bool IncludeCorrelationIds { get; set; } = true;

    /// <summary>
    /// Gets or sets whether to log file paths with cross-platform normalization.
    /// </summary>
    public bool NormalizeFilePaths { get; set; } = true;

    /// <summary>
    /// Gets or sets whether to enable thread-safe logging for parallel operations.
    /// </summary>
    public bool EnableThreadSafeLogging { get; set; } = true;

    /// <summary>
    /// Gets or sets the log output format.
    /// </summary>
    public LogOutputFormat OutputFormat { get; set; } = LogOutputFormat.Standard;

    /// <summary>
    /// Gets or sets custom log categories to include/exclude.
    /// </summary>
    public List<string> LogCategories { get; set; } = new();

    /// <summary>
    /// Gets or sets whether to exclude categories (true) or include them (false).
    /// </summary>
    public bool ExcludeCategories { get; set; } = false;

    /// <summary>
    /// Gets or sets custom log scopes for analysis operations.
    /// </summary>
    public List<string> LogScopes { get; set; } = new();

    /// <summary>
    /// Validates the logging configuration according to data model rules.
    /// </summary>
    /// <returns>A list of validation errors, empty if valid.</returns>
    public List<string> Validate()
    {
        var errors = new List<string>();

        // If file logging is enabled, log file path must be provided
        if (EnableFileLogging && string.IsNullOrWhiteSpace(LogFilePath))
        {
            errors.Add("LogFilePath must be provided when EnableFileLogging is true");
        }

        // MaxLogFileSizeMb must be positive
        if (MaxLogFileSizeMb <= 0)
        {
            errors.Add("MaxLogFileSizeMb must be positive");
        }

        // MaxLogFileSizeMb should be reasonable
        if (MaxLogFileSizeMb > 1024) // 1GB
        {
            errors.Add("MaxLogFileSizeMb should not exceed 1GB for practical reasons");
        }

        // MaxLogFiles must be positive
        if (MaxLogFiles <= 0)
        {
            errors.Add("MaxLogFiles must be positive");
        }

        // MaxLogFiles should be reasonable
        if (MaxLogFiles > 100)
        {
            errors.Add("MaxLogFiles should not exceed 100 for practical reasons");
        }

        // If structured logging is enabled, we should have correlation IDs
        if (EnableStructuredLogging && !IncludeCorrelationIds)
        {
            errors.Add("IncludeCorrelationIds is recommended when EnableStructuredLogging is true");
        }

        // Log categories validation
        if (LogCategories != null)
        {
            foreach (var category in LogCategories)
            {
                if (string.IsNullOrWhiteSpace(category))
                {
                    errors.Add("Log categories cannot be null or empty");
                }
            }
        }

        // Log scopes validation
        if (LogScopes != null)
        {
            foreach (var scope in LogScopes)
            {
                if (string.IsNullOrWhiteSpace(scope))
                {
                    errors.Add("Log scopes cannot be null or empty");
                }
            }
        }

        return errors;
    }

    /// <summary>
    /// Gets whether the logging configuration is valid.
    /// </summary>
    public bool IsValid => !Validate().Any();

    /// <summary>
    /// Gets the maximum file size in bytes.
    /// </summary>
    public long MaxLogFileSizeBytes => MaxLogFileSizeMb * 1024 * 1024;

    /// <summary>
    /// Gets a default log file path if none is provided.
    /// </summary>
    public string DefaultLogFilePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "UnusedCodeAnalyzer",
        "logs",
        "unused-code-analyzer-{Date}.log");

    /// <summary>
    /// Gets the effective log file path.
    /// </summary>
    public string EffectiveLogFilePath => LogFilePath ?? DefaultLogFilePath;

    /// <summary>
    /// Creates a default logging configuration.
    /// </summary>
    public static LoggingConfiguration Default => new()
    {
        MinimumLevel = AnalysisLogLevel.Information,
        EnableConsoleLogging = true,
        EnableFileLogging = false,
        EnableDebugLogging = false,
        EnableStructuredLogging = false,
        EnablePerformanceLogging = false,
        LogFilePath = null,
        MaxLogFileSizeMb = 100,
        MaxLogFiles = 10,
        IncludeCorrelationIds = true,
        NormalizeFilePaths = true,
        EnableThreadSafeLogging = true,
        OutputFormat = LogOutputFormat.Standard,
        LogCategories = new List<string>(),
        ExcludeCategories = false,
        LogScopes = new List<string> { "Analysis", "Performance", "ErrorHandling" }
    };
}

/// <summary>
/// Represents the log levels for the logging system.
/// </summary>
public enum AnalysisLogLevel
{
    /// <summary>
    /// Trace level logging.
    /// </summary>
    Trace = 0,

    /// <summary>
    /// Debug level logging.
    /// </summary>
    Debug = 1,

    /// <summary>
    /// Information level logging.
    /// </summary>
    Information = 2,

    /// <summary>
    /// Warning level logging.
    /// </summary>
    Warning = 3,

    /// <summary>
    /// Error level logging.
    /// </summary>
    Error = 4,

    /// <summary>
    /// Critical level logging.
    /// </summary>
    Critical = 5,

    /// <summary>
    /// No logging.
    /// </summary>
    None = 6
}

/// <summary>
/// Represents the output format for logging.
/// </summary>
public enum LogOutputFormat
{
    /// <summary>
    /// Standard text format.
    /// </summary>
    Standard,

    /// <summary>
    /// Structured JSON format.
    /// </summary>
    Structured,

    /// <summary>
    /// Compact format for production.
    /// </summary>
    Compact,

    /// <summary>
    /// Detailed format with full context.
    /// </summary>
    Verbose
}