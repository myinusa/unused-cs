# Interface Contracts: Unused Code & File Reporter

**Date**: 2025-10-23
**Purpose**: Define service interfaces and contracts for the analysis system

## Core Service Interfaces

### 1. Analysis Engine Interfaces

#### ISolutionAnalyzer
```csharp
/// <summary>
/// Analyzes entire .NET solutions for unused code and files
/// </summary>
public interface ISolutionAnalyzer
{
    /// <summary>
    /// Analyzes a solution for unused code and files
    /// </summary>
    /// <param name="solutionPath">Path to the .sln file</param>
    /// <param name="configuration">Analysis configuration</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Complete solution analysis results</returns>
    Task<SolutionAnalysis> AnalyzeSolutionAsync(
        string solutionPath,
        AnalysisConfiguration configuration,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Validates that a solution can be analyzed
    /// </summary>
    /// <param name="solutionPath">Path to the .sln file</param>
    /// <returns>Validation result with detailed information</returns>
    Task<SolutionValidationResult> ValidateSolutionAsync(string solutionPath);
}
```

#### IProjectAnalyzer
```csharp
/// <summary>
/// Analyzes individual projects within a solution
/// </summary>
public interface IProjectAnalyzer
{
    /// <summary>
    /// Analyzes a project for unused symbols and files
    /// </summary>
    /// <param name="project">Roslyn project representation</param>
    /// <param name="configuration">Analysis configuration</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Project analysis results</returns>
    Task<ProjectAnalysis> AnalyzeProjectAsync(
        Project project,
        AnalysisConfiguration configuration,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Extracts symbols from a project compilation
    /// </summary>
    /// <param name="compilation">Project compilation</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>All extractable symbols from the project</returns>
    IAsyncEnumerable<ISymbol> ExtractSymbolsAsync(
        Compilation compilation,
        CancellationToken cancellationToken = default);
}
```

#### ISymbolAnalyzer
```csharp
/// <summary>
/// Analyzes individual symbols for usage and reference patterns
/// </summary>
public interface ISymbolAnalyzer
{
    /// <summary>
    /// Determines if a symbol is unused within the solution
    /// </summary>
    /// <param name="symbol">The symbol to analyze</param>
    /// <param name="compilation">Compilation context</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Symbol usage analysis result</returns>
    Task<SymbolUsageResult> AnalyzeSymbolUsageAsync(
        ISymbol symbol,
        Compilation compilation,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Finds all references to a symbol across the solution
    /// </summary>
    /// <param name="symbol">The symbol to find references for</param>
    /// <param name="solution">Solution context</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>All reference locations for the symbol</returns>
    IAsyncEnumerable<ReferenceLocation> FindReferencesAsync(
        ISymbol symbol,
        Solution solution,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Determines if a symbol is accessed through reflection or other dynamic means
    /// </summary>
    /// <param name="symbol">The symbol to check</param>
    /// <param name="compilation">Compilation context</param>
    /// <returns>True if symbol is dynamically accessed</returns>
    Task<bool> IsDynamicallyAccessedAsync(ISymbol symbol, Compilation compilation);
}
```

#### IFileAnalyzer
```csharp
/// <summary>
/// Analyzes source files for unused code
/// </summary>
public interface IFileAnalyzer
{
    /// <summary>
    /// Analyzes a source file for unused symbols
    /// </summary>
    /// <param name="filePath">Path to the source file</param>
    /// <param name="project">Containing project</param>
    /// <param name="configuration">Analysis configuration</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>File analysis results</returns>
    Task<SourceFileAnalysis> AnalyzeFileAsync(
        string filePath,
        Project project,
        AnalysisConfiguration configuration,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Determines if a file is completely unused
    /// </summary>
    /// <param name="filePath">Path to the source file</param>
    /// <param name="unusedSymbols">List of unused symbols in the file</param>
    /// <returns>True if the file is completely unused</returns>
    bool IsFileCompletelyUnused(string filePath, IEnumerable<UnusedSymbol> unusedSymbols);

    /// <summary>
    /// Estimates lines of code in a file
    /// </summary>
    /// <param name="filePath">Path to the source file</param>
    /// <returns>Estimated lines of code</returns>
    Task<int> EstimateLinesOfCodeAsync(string filePath);
}
```

### 2. Configuration Interfaces

#### IConfigurationLoader
```csharp
/// <summary>
/// Loads and manages analysis configuration
/// </summary>
public interface IConfigurationLoader
{
    /// <summary>
    /// Loads configuration from the solution directory
    /// </summary>
    /// <param name="solutionPath">Path to the solution file</param>
    /// <returns>Loaded configuration</returns>
    Task<AnalysisConfiguration> LoadConfigurationAsync(string solutionPath);

    /// <summary>
    /// Loads configuration from a specific file path
    /// </summary>
    /// <param name="configPath">Path to the configuration file</param>
    /// <returns>Loaded configuration</returns>
    Task<AnalysisConfiguration> LoadConfigurationFromFileAsync(string configPath);

    /// <summary>
    /// Validates the provided configuration
    /// </summary>
    /// <param name="configuration">Configuration to validate</param>
    /// <returns>Validation result</returns>
    ConfigurationValidationResult ValidateConfiguration(AnalysisConfiguration configuration);
}
```

#### IIgnoreRuleEngine
```csharp
/// <summary>
/// Evaluates ignore rules for files and symbols
/// </summary>
public interface IIgnoreRuleEngine
{
    /// <summary>
    /// Determines if a file should be ignored based on ignore rules
    /// </summary>
    /// <param name="filePath">Path to the file</param>
    /// <param name="configuration">Ignore configuration</param>
    /// <returns>True if the file should be ignored</returns>
    Task<bool> ShouldIgnoreFileAsync(string filePath, IgnoreConfiguration configuration);

    /// <summary>
    /// Determines if a symbol should be ignored based on ignore rules
    /// </summary>
    /// <param name="symbol">The symbol to check</param>
    /// <param name="configuration">Ignore configuration</param>
    /// <returns>True if the symbol should be ignored</returns>
    Task<bool> ShouldIgnoreSymbolAsync(ISymbol symbol, IgnoreConfiguration configuration);

    /// <summary>
    /// Determines if a project should be ignored based on ignore rules
    /// </summary>
    /// <param name="projectPath">Path to the project file</param>
    /// <param name="configuration">Ignore configuration</param>
    /// <returns>True if the project should be ignored</returns>
    Task<bool> ShouldIgnoreProjectAsync(string projectPath, IgnoreConfiguration configuration);
}
```

### 3. Output Interfaces

#### IReportGenerator
```csharp
/// <summary>
/// Generates analysis reports in various formats
/// </summary>
public interface IReportGenerator
{
    /// <summary>
    /// Generates a report in the specified format
    /// </summary>
    /// <param name="analysis">Complete solution analysis</param>
    /// <param name="format">Output format</param>
    /// <param name="outputPath">Optional output file path</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Report generation result</returns>
    Task<ReportGenerationResult> GenerateReportAsync(
        SolutionAnalysis analysis,
        OutputFormat format,
        string? outputPath = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets supported output formats
    /// </summary>
    /// <returns>Collection of supported output formats</returns>
    IEnumerable<OutputFormat> GetSupportedFormats();
}
```

#### IConsoleReporter
```csharp
/// <summary>
/// Handles console output and progress reporting
/// </summary>
public interface IConsoleReporter
{
    /// <summary>
    /// Reports analysis progress to the console
    /// </summary>
    /// <param name="progress">Progress information</param>
    Task ReportProgressAsync(AnalysisProgress progress);

    /// <summary>
    /// Writes analysis results to the console
    /// </summary>
    /// <param name="analysis">Complete solution analysis</param>
    /// <param name="options">Console output options</param>
    Task WriteResultsAsync(SolutionAnalysis analysis, ConsoleOutputOptions options);

    /// <summary>
    /// Writes analysis summary to the console
    /// </summary>
    /// <param name="analysis">Complete solution analysis</param>
    Task WriteSummaryAsync(SolutionAnalysis analysis);
}
```

### 4. Performance Interfaces

#### ICacheManager
```csharp
/// <summary>
/// Manages caching for analysis results
/// </summary>
public interface ICacheManager
{
    /// <summary>
    /// Gets cached analysis results if available and valid
    /// </summary>
    /// <param name="solutionPath">Path to the solution</param>
    /// <param name="configurationHash">Hash of the analysis configuration</param>
    /// <returns>Cached analysis or null if not available</returns>
    Task<SolutionAnalysis?> GetCachedAnalysisAsync(string solutionPath, string configurationHash);

    /// <summary>
    /// Caches analysis results for future use
    /// </summary>
    /// <param name="solutionPath">Path to the solution</param>
    /// <param name="configurationHash">Hash of the analysis configuration</param>
    /// <param name="analysis">Analysis results to cache</param>
    Task CacheAnalysisAsync(string solutionPath, string configurationHash, SolutionAnalysis analysis);

    /// <summary>
    /// Invalidates cache for a specific solution
    /// </summary>
    /// <param name="solutionPath">Path to the solution</param>
    Task InvalidateCacheAsync(string solutionPath);

    /// <summary>
    /// Clears all cached analysis results
    /// </summary>
    Task ClearCacheAsync();
}
```

#### IPerformanceMonitor
```csharp
/// <summary>
/// Monitors and records performance metrics during analysis
/// </summary>
public interface IPerformanceMonitor
{
    /// <summary>
    /// Starts monitoring a new analysis session
    /// </summary>
    /// <param name="sessionName">Name of the analysis session</param>
    void StartSession(string sessionName);

    /// <summary>
    /// Records a performance metric
    /// </summary>
    /// <param name="metricName">Name of the metric</param>
    /// <param name="value">Metric value</param>
    /// <param name="category">Optional category for the metric</param>
    void RecordMetric(string metricName, TimeSpan value, string? category = null);

    /// <summary>
    /// Records a performance metric with numeric value
    /// </summary>
    /// <param name="metricName">Name of the metric</param>
    /// <param name="value">Metric value</param>
    /// <param name="category">Optional category for the metric</param>
    void RecordMetric(string metricName, long value, string? category = null);

    /// <summary>
    /// Gets performance metrics for the current session
    /// </summary>
    /// <returns>Performance metrics for the session</returns>
    PerformanceMetrics GetSessionMetrics();

    /// <summary>
    /// Ends the current monitoring session
    /// </summary>
    void EndSession();
}
```

## Result Types

### Analysis Results

#### SolutionValidationResult
```csharp
public class SolutionValidationResult
{
    public bool IsValid { get; set; }
    public List<ValidationError> Errors { get; set; } = new();
    public List<ValidationWarning> Warnings { get; set; } = new();
    public SolutionInfo SolutionInfo { get; set; }
}
```

#### SymbolUsageResult
```csharp
public class SymbolUsageResult
{
    public bool IsUsed { get; set; }
    public List<ReferenceLocation> References { get; set; } = new();
    public SymbolReason Reason { get; set; }
    public ConfidenceLevel Confidence { get; set; }
    public List<string> Notes { get; set; } = new();
}
```

#### ReportGenerationResult
```csharp
public class ReportGenerationResult
{
    public bool Success { get; set; }
    public string? OutputPath { get; set; }
    public long FileSize { get; set; }
    public TimeSpan GenerationTime { get; set; }
    public List<string> Warnings { get; set; } = new();
    public List<string> Errors { get; set; } = new();
}
```

## Configuration Options

### ConsoleOutputOptions
```csharp
public class ConsoleOutputOptions
{
    public bool ShowDetails { get; set; } = true;
    public bool ShowProgress { get; set; } = true;
    public bool ShowStatistics { get; set; } = true;
    public bool ShowWarnings { get; set; } = true;
    public OutputVerbosity Verbosity { get; set; } = OutputVerbosity.Normal;
}
```

### OutputFormat
```csharp
public enum OutputFormat
{
    Console,
    Json,
    Csv,
    Xml,
    Markdown
}
```

### OutputVerbosity
```csharp
public enum OutputVerbosity
{
    Minimal,
    Normal,
    Detailed,
    Verbose
}
```

These interface contracts provide a clean, testable, and extensible foundation for implementing the Unused Code & File Reporter system while maintaining separation of concerns and dependency injection capabilities.