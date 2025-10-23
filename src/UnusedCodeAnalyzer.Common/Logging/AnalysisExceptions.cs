using System.Runtime.Serialization;

namespace UnusedCodeAnalyzer.Common.Logging;

/// <summary>
/// Base exception for all analysis-related errors.
/// </summary>
public abstract class AnalysisException : Exception
{
    /// <summary>
    /// Gets the correlation ID for tracking the error across the analysis session.
    /// </summary>
    public string? CorrelationId { get; }

    /// <summary>
    /// Gets the component that threw the exception.
    /// </summary>
    public string? Component { get; }

    /// <summary>
    /// Gets the operation that was being performed when the exception occurred.
    /// </summary>
    public string? Operation { get; }

    /// <summary>
    /// Gets additional context about the error.
    /// </summary>
    public Dictionary<string, object> Context { get; }

    protected AnalysisException(string? correlationId = null, string? component = null, string? operation = null)
        : base()
    {
        CorrelationId = correlationId;
        Component = component;
        Operation = operation;
        Context = new Dictionary<string, object>();
    }

    protected AnalysisException(string message, string? correlationId = null, string? component = null, string? operation = null)
        : base(message)
    {
        CorrelationId = correlationId;
        Component = component;
        Operation = operation;
        Context = new Dictionary<string, object>();
    }

    protected AnalysisException(string message, Exception innerException, string? correlationId = null, string? component = null, string? operation = null)
        : base(message, innerException)
    {
        CorrelationId = correlationId;
        Component = component;
        Operation = operation;
        Context = new Dictionary<string, object>();
    }

    [Obsolete("This API supports obsolete formatter-based serialization. It should not be called or extended by application code.")]
    protected AnalysisException(SerializationInfo info, StreamingContext context) : base(info, context)
    {
        CorrelationId = info.GetString(nameof(CorrelationId));
        Component = info.GetString(nameof(Component));
        Operation = info.GetString(nameof(Operation));
        Context = (Dictionary<string, object>?)info.GetValue(nameof(Context), typeof(Dictionary<string, object>)) ?? new Dictionary<string, object>();
    }

    /// <summary>
    /// Adds context information to the exception.
    /// </summary>
    /// <param name="key">The context key.</param>
    /// <param name="value">The context value.</param>
    public void AddContext(string key, object value)
    {
        Context[key] = value;
    }

    [Obsolete("This API supports obsolete formatter-based serialization. It should not be called or extended by application code.")]
    public override void GetObjectData(SerializationInfo info, StreamingContext context)
    {
        base.GetObjectData(info, context);
        info.AddValue(nameof(CorrelationId), CorrelationId);
        info.AddValue(nameof(Component), Component);
        info.AddValue(nameof(Operation), Operation);
        info.AddValue(nameof(Context), Context);
    }
}

/// <summary>
/// Exception thrown when there are errors in the analysis configuration.
/// </summary>
public class ConfigurationException : AnalysisException
{
    /// <summary>
    /// Gets the configuration property that caused the error.
    /// </summary>
    public string? PropertyName { get; }

    /// <summary>
    /// Gets the validation errors that occurred.
    /// </summary>
    public List<string> ValidationErrors { get; }

    public ConfigurationException(string message, string? propertyName = null, string? correlationId = null)
        : base(message, correlationId, "Configuration", "Validation")
    {
        PropertyName = propertyName;
        ValidationErrors = new List<string>();
    }

    public ConfigurationException(string message, List<string> validationErrors, string? correlationId = null)
        : base(message, correlationId, "Configuration", "Validation")
    {
        ValidationErrors = validationErrors ?? new List<string>();
    }

    public ConfigurationException(string message, Exception innerException, string? propertyName = null, string? correlationId = null)
        : base(message, innerException, correlationId, "Configuration", "Validation")
    {
        PropertyName = propertyName;
        ValidationErrors = new List<string>();
    }
}

/// <summary>
/// Exception thrown when projects fail to load during analysis.
/// </summary>
public class ProjectLoadException : AnalysisException
{
    /// <summary>
    /// Gets the path to the project file that failed to load.
    /// </summary>
    public string? ProjectPath { get; }

    /// <summary>
    /// Gets the reason for the load failure.
    /// </summary>
    public ProjectLoadFailureReason FailureReason { get; }

    public ProjectLoadException(string message, string? projectPath = null, ProjectLoadFailureReason failureReason = ProjectLoadFailureReason.Unknown, string? correlationId = null)
        : base(message, correlationId, "ProjectLoader", "LoadProject")
    {
        ProjectPath = projectPath;
        FailureReason = failureReason;
        AddContext("ProjectPath", projectPath ?? "Unknown");
        AddContext("FailureReason", failureReason.ToString());
    }

    public ProjectLoadException(string message, Exception innerException, string? projectPath = null, ProjectLoadFailureReason failureReason = ProjectLoadFailureReason.Unknown, string? correlationId = null)
        : base(message, innerException, correlationId, "ProjectLoader", "LoadProject")
    {
        ProjectPath = projectPath;
        FailureReason = failureReason;
        AddContext("ProjectPath", projectPath ?? "Unknown");
        AddContext("FailureReason", failureReason.ToString());
    }
}

/// <summary>
/// Exception thrown when solution analysis fails.
/// </summary>
public class SolutionAnalysisException : AnalysisException
{
    /// <summary>
    /// Gets the path to the solution file that failed to analyze.
    /// </summary>
    public string? SolutionPath { get; }

    /// <summary>
    /// Gets the projects that failed during analysis.
    /// </summary>
    public List<string> FailedProjects { get; }

    public SolutionAnalysisException(string message, string? solutionPath = null, string? correlationId = null)
        : base(message, correlationId, "SolutionAnalyzer", "AnalyzeSolution")
    {
        SolutionPath = solutionPath;
        FailedProjects = new List<string>();
        AddContext("SolutionPath", solutionPath ?? "Unknown");
    }

    public SolutionAnalysisException(string message, List<string> failedProjects, string? solutionPath = null, string? correlationId = null)
        : base(message, correlationId, "SolutionAnalyzer", "AnalyzeSolution")
    {
        SolutionPath = solutionPath;
        FailedProjects = failedProjects ?? new List<string>();
        AddContext("SolutionPath", solutionPath ?? "Unknown");
        AddContext("FailedProjectsCount", FailedProjects.Count);
    }

    public SolutionAnalysisException(string message, Exception innerException, string? solutionPath = null, string? correlationId = null)
        : base(message, innerException, correlationId, "SolutionAnalyzer", "AnalyzeSolution")
    {
        SolutionPath = solutionPath;
        FailedProjects = new List<string>();
        AddContext("SolutionPath", solutionPath ?? "Unknown");
    }
}

/// <summary>
/// Exception thrown when symbol analysis encounters errors.
/// </summary>
public class SymbolAnalysisException : AnalysisException
{
    /// <summary>
    /// Gets the symbol that failed to analyze.
    /// </summary>
    public string? SymbolName { get; }

    /// <summary>
    /// Gets the containing document for the symbol.
    /// </summary>
    public string? DocumentPath { get; }

    /// <summary>
    /// Gets the type of analysis that failed.
    /// </summary>
    public SymbolAnalysisType AnalysisType { get; }

    public SymbolAnalysisException(string message, string? symbolName = null, string? documentPath = null, SymbolAnalysisType analysisType = SymbolAnalysisType.Unknown, string? correlationId = null)
        : base(message, correlationId, "SymbolAnalyzer", "AnalyzeSymbol")
    {
        SymbolName = symbolName;
        DocumentPath = documentPath;
        AnalysisType = analysisType;
        AddContext("SymbolName", symbolName ?? "Unknown");
        AddContext("DocumentPath", documentPath ?? "Unknown");
        AddContext("AnalysisType", analysisType.ToString());
    }

    public SymbolAnalysisException(string message, Exception innerException, string? symbolName = null, string? documentPath = null, SymbolAnalysisType analysisType = SymbolAnalysisType.Unknown, string? correlationId = null)
        : base(message, innerException, correlationId, "SymbolAnalyzer", "AnalyzeSymbol")
    {
        SymbolName = symbolName;
        DocumentPath = documentPath;
        AnalysisType = analysisType;
        AddContext("SymbolName", symbolName ?? "Unknown");
        AddContext("DocumentPath", documentPath ?? "Unknown");
        AddContext("AnalysisType", analysisType.ToString());
    }
}

/// <summary>
/// Exception thrown when file analysis encounters errors.
/// </summary>
public class FileAnalysisException : AnalysisException
{
    /// <summary>
    /// Gets the path to the file that failed to analyze.
    /// </summary>
    public string? FilePath { get; }

    /// <summary>
    /// Gets the type of file analysis that failed.
    /// </summary>
    public FileAnalysisType AnalysisType { get; }

    public FileAnalysisException(string message, string? filePath = null, FileAnalysisType analysisType = FileAnalysisType.Unknown, string? correlationId = null)
        : base(message, correlationId, "FileAnalyzer", "AnalyzeFile")
    {
        FilePath = filePath;
        AnalysisType = analysisType;
        AddContext("FilePath", filePath ?? "Unknown");
        AddContext("AnalysisType", analysisType.ToString());
    }

    public FileAnalysisException(string message, Exception innerException, string? filePath = null, FileAnalysisType analysisType = FileAnalysisType.Unknown, string? correlationId = null)
        : base(message, innerException, correlationId, "FileAnalyzer", "AnalyzeFile")
    {
        FilePath = filePath;
        AnalysisType = analysisType;
        AddContext("FilePath", filePath ?? "Unknown");
        AddContext("AnalysisType", analysisType.ToString());
    }
}

/// <summary>
/// Exception thrown when report generation fails.
/// </summary>
public class ReportGenerationException : AnalysisException
{
    /// <summary>
    /// Gets the output format that failed to generate.
    /// </summary>
    public string? OutputFormat { get; }

    /// <summary>
    /// Gets the output path for the report.
    /// </summary>
    public string? OutputPath { get; }

    public ReportGenerationException(string message, string? outputFormat = null, string? outputPath = null, string? correlationId = null)
        : base(message, correlationId, "ReportGenerator", "GenerateReport")
    {
        OutputFormat = outputFormat;
        OutputPath = outputPath;
        AddContext("OutputFormat", outputFormat ?? "Unknown");
        AddContext("OutputPath", outputPath ?? "Unknown");
    }

    public ReportGenerationException(string message, Exception innerException, string? outputFormat = null, string? outputPath = null, string? correlationId = null)
        : base(message, innerException, correlationId, "ReportGenerator", "GenerateReport")
    {
        OutputFormat = outputFormat;
        OutputPath = outputPath;
        AddContext("OutputFormat", outputFormat ?? "Unknown");
        AddContext("OutputPath", outputPath ?? "Unknown");
    }
}

/// <summary>
/// Exception thrown when performance thresholds are exceeded.
/// </summary>
public class PerformanceException : AnalysisException
{
    /// <summary>
    /// Gets the performance metric that exceeded the threshold.
    /// </summary>
    public string? MetricName { get; }

    /// <summary>
    /// Gets the actual value of the metric.
    /// </summary>
    public double ActualValue { get; }

    /// <summary>
    /// Gets the threshold value that was exceeded.
    /// </summary>
    public double ThresholdValue { get; }

    public PerformanceException(string message, string? metricName = null, double actualValue = 0, double thresholdValue = 0, string? correlationId = null)
        : base(message, correlationId, "PerformanceMonitor", "CheckThresholds")
    {
        MetricName = metricName;
        ActualValue = actualValue;
        ThresholdValue = thresholdValue;
        AddContext("MetricName", metricName ?? "Unknown");
        AddContext("ActualValue", actualValue);
        AddContext("ThresholdValue", thresholdValue);
    }

    public PerformanceException(string message, Exception innerException, string? metricName = null, double actualValue = 0, double thresholdValue = 0, string? correlationId = null)
        : base(message, innerException, correlationId, "PerformanceMonitor", "CheckThresholds")
    {
        MetricName = metricName;
        ActualValue = actualValue;
        ThresholdValue = thresholdValue;
        AddContext("MetricName", metricName ?? "Unknown");
        AddContext("ActualValue", actualValue);
        AddContext("ThresholdValue", thresholdValue);
    }
}

/// <summary>
/// Reasons for project load failures.
/// </summary>
public enum ProjectLoadFailureReason
{
    /// <summary>
    /// Unknown failure reason.
    /// </summary>
    Unknown,

    /// <summary>
    /// Project file not found.
    /// </summary>
    FileNotFound,

    /// <summary>
    /// Invalid project file format.
    /// </summary>
    InvalidFormat,

    /// <summary>
    /// Missing dependencies.
    /// </summary>
    MissingDependencies,

    /// <summary>
    /// Compilation errors.
    /// </summary>
    CompilationErrors,

    /// <summary>
    /// Access denied.
    /// </summary>
    AccessDenied,

    /// <summary>
    /// Timeout during loading.
    /// </summary>
    Timeout,

    /// <summary>
    /// Insufficient memory.
    /// </summary>
    InsufficientMemory,

    /// <summary>
    /// Target framework not supported.
    /// </summary>
    UnsupportedTargetFramework
}

/// <summary>
/// Types of symbol analysis operations.
/// </summary>
public enum SymbolAnalysisType
{
    /// <summary>
    /// Unknown analysis type.
    /// </summary>
    Unknown,

    /// <summary>
    /// Reference discovery.
    /// </summary>
    ReferenceDiscovery,

    /// <summary>
    /// Usage analysis.
    /// </summary>
    UsageAnalysis,

    /// <summary>
    /// Accessibility analysis.
    /// </summary>
    AccessibilityAnalysis,

    /// <summary>
    /// Dynamic access detection.
    /// </summary>
    DynamicAccessDetection,

    /// <summary>
    /// Symbol validation.
    /// </summary>
    Validation
}

/// <summary>
/// Types of file analysis operations.
/// </summary>
public enum FileAnalysisType
{
    /// <summary>
    /// Unknown analysis type.
    /// </summary>
    Unknown,

    /// <summary>
    /// Syntax analysis.
    /// </summary>
    SyntaxAnalysis,

    /// <summary>
    /// Semantic analysis.
    /// </summary>
    SemanticAnalysis,

    /// <summary>
    /// Content analysis.
    /// </summary>
    ContentAnalysis,

    /// <summary>
    /// Reference extraction.
    /// </summary>
    ReferenceExtraction,

    /// <summary>
    /// File validation.
    /// </summary>
    Validation
}