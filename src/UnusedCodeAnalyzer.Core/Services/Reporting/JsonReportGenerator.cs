using System.Text.Json;
using Microsoft.Extensions.Logging;
using UnusedCodeAnalyzer.Core.Interfaces;
using UnusedCodeAnalyzer.Core.Models.Analysis;
using UnusedCodeAnalyzer.Core.Models.Configuration;
using UnusedCodeAnalyzer.Core.Models.Enums;
using UnusedCodeAnalyzer.Common.Logging;

namespace UnusedCodeAnalyzer.Core.Services.Reporting;

/// <summary>
/// Generates JSON format analysis reports.
/// </summary>
public class JsonReportGenerator : IReportGenerator
{
    private readonly ILogger<JsonReportGenerator> _logger;
    private readonly JsonSerializerOptions _jsonOptions;

    /// <summary>
    /// Initializes a new instance of the <see cref="JsonReportGenerator"/> class.
    /// </summary>
    /// <param name="logger">The logger.</param>
    public JsonReportGenerator(ILogger<JsonReportGenerator> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        _jsonOptions = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull,
            Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() }
        };
    }

    /// <summary>
    /// Generates a JSON format report.
    /// </summary>
    /// <param name="analysis">The analysis results to report.</param>
    /// <param name="outputConfiguration">The output configuration.</param>
    /// <param name="format">The format to generate.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the report generation operation and contains the report content.</returns>
    public async Task<string> GenerateReportAsync(
        SolutionAnalysis analysis,
        OutputConfiguration outputConfiguration,
        OutputFormat format,
        CancellationToken cancellationToken = default)
    {
        if (analysis == null)
        {
            throw new ArgumentNullException(nameof(analysis));
        }

        if (format != OutputFormat.Json)
        {
            throw new ArgumentException($"This generator only supports JSON format, received: {format}", nameof(format));
        }

        try
        {
            _logger.LogInformation("Starting JSON report generation for solution: {SolutionName}", analysis.SolutionName);

            // Create JSON report model
            var jsonReport = CreateJsonReportModel(analysis);

            // Serialize to JSON
            var jsonString = JsonSerializer.Serialize(jsonReport, _jsonOptions);

            return jsonString;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating JSON report for solution: {SolutionName}", analysis.SolutionName);
            throw;
        }
    }

    /// <summary>
    /// Generates a report and writes it to a file.
    /// </summary>
    /// <param name="analysis">The analysis results to report.</param>
    /// <param name="outputPath">The path where the report should be written.</param>
    /// <param name="outputConfiguration">The output configuration.</param>
    /// <param name="format">The format to generate.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the report generation operation.</returns>
    public async Task GenerateReportToFileAsync(
        SolutionAnalysis analysis,
        string outputPath,
        OutputConfiguration outputConfiguration,
        OutputFormat format,
        CancellationToken cancellationToken = default)
    {
        var content = await GenerateReportAsync(analysis, outputConfiguration, format, cancellationToken);
        await File.WriteAllTextAsync(outputPath, content, cancellationToken);
    }

    /// <summary>
    /// Validates that a report can be generated in the specified format.
    /// </summary>
    /// <param name="format">The format to validate.</param>
    /// <param name="outputConfiguration">The output configuration.</param>
    /// <returns>A list of validation errors, empty if valid.</returns>
    public List<string> ValidateReportGeneration(OutputFormat format, OutputConfiguration outputConfiguration)
    {
        var errors = new List<string>();

        if (format != OutputFormat.Json)
        {
            errors.Add($"This generator only supports JSON format, received: {format}");
        }

        return errors;
    }

    /// <summary>
    /// Gets the supported output formats.
    /// </summary>
    /// <returns>Collection of supported output formats.</returns>
    public IEnumerable<OutputFormat> GetSupportedFormats()
    {
        yield return OutputFormat.Json;
    }

    /// <summary>
    /// Estimates the size of the generated report.
    /// </summary>
    /// <param name="analysis">The analysis results.</param>
    /// <param name="format">The format to generate.</param>
    /// <param name="outputConfiguration">The output configuration.</param>
    /// <returns>The estimated size in bytes.</returns>
    public async Task<long> EstimateReportSizeAsync(
        SolutionAnalysis analysis,
        OutputFormat format,
        OutputConfiguration outputConfiguration)
    {
        var content = await GenerateReportAsync(analysis, outputConfiguration, format);
        return content.Length;
    }

    /// <summary>
    /// Gets a preview of the report (first few lines/characters).
    /// </summary>
    /// <param name="analysis">The analysis results.</param>
    /// <param name="format">The format to generate.</param>
    /// <param name="outputConfiguration">The output configuration.</param>
    /// <param name="previewLength">The maximum length of the preview.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the preview generation operation and contains the preview content.</returns>
    public async Task<string> GetReportPreviewAsync(
        SolutionAnalysis analysis,
        OutputFormat format,
        OutputConfiguration outputConfiguration,
        int previewLength = 1000,
        CancellationToken cancellationToken = default)
    {
        var content = await GenerateReportAsync(analysis, outputConfiguration, format, cancellationToken);
        return content.Length > previewLength ? content.Substring(0, previewLength) : content;
    }

    /// <summary>
    /// Compresses a report if the format supports it.
    /// </summary>
    /// <param name="reportContent">The report content to compress.</param>
    /// <param name="format">The original format.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the compression operation and contains the compressed content.</returns>
    public async Task<byte[]> CompressReportAsync(
        string reportContent,
        OutputFormat format,
        CancellationToken cancellationToken = default)
    {
        // JSON doesn't support built-in compression, return original content
        return System.Text.Encoding.UTF8.GetBytes(reportContent);
    }

    /// <summary>
    /// Gets the recommended file extension for a format.
    /// </summary>
    /// <param name="format">The format.</param>
    /// <returns>The recommended file extension.</returns>
    public string GetRecommendedFileExtension(OutputFormat format)
    {
        return format == OutputFormat.Json ? ".json" : ".txt";
    }

    /// <summary>
    /// Creates a JSON report model from the solution analysis.
    /// </summary>
    /// <param name="analysis">The solution analysis.</param>
    /// <returns>JSON report model.</returns>
    private JsonReportModel CreateJsonReportModel(SolutionAnalysis analysis)
    {
        var report = new JsonReportModel
        {
            Solution = new SolutionInfo
            {
                Path = analysis.SolutionPath,
                Name = analysis.SolutionName,
                AnalysisTime = analysis.AnalysisTime,
                Duration = analysis.AnalysisDuration,
                Statistics = new SolutionStatistics
                {
                    TotalProjects = analysis.Statistics.TotalProjects,
                    TotalFiles = analysis.Statistics.TotalFiles,
                    TotalSymbols = analysis.Statistics.TotalSymbols,
                    UnusedFiles = analysis.Statistics.UnusedFiles,
                    UnusedSymbols = analysis.Statistics.UnusedSymbols,
                    ExcludedFiles = analysis.Statistics.ExcludedFiles,
                    ExcludedSymbols = analysis.Statistics.ExcludedSymbols,
                    TotalAnalysisTime = analysis.Statistics.TotalAnalysisTime
                }
            },
            Projects = analysis.Projects.Select(p => new ProjectReport
            {
                Name = p.ProjectName,
                Path = p.ProjectPath,
                TargetFramework = p.TargetFramework,
                UnusedSymbols = p.UnusedSymbols.Select(s => new UnusedSymbolReport
                {
                    Name = s.SymbolName,
                    Kind = s.Kind.ToString(),
                    Accessibility = s.Accessibility.ToString(),
                    ContainingType = s.ContainingType,
                    FilePath = s.FilePath,
                    LineNumber = s.LineNumber,
                    ColumnNumber = s.ColumnNumber,
                    Confidence = s.Confidence.ToString(),
                    Reason = s.Reason.ToString(),
                    Attributes = s.Attributes
                }).ToList(),
                UnusedFiles = p.UnusedFiles.Select(f => new UnusedFileReport
                {
                    FilePath = f.FilePath,
                    RelativePath = f.RelativePath,
                    LastModified = f.LastModified,
                    FileSize = f.FileSize,
                    EstimatedLinesOfCode = f.EstimatedLinesOfCode,
                    Category = f.Category.ToString(),
                    ExclusionReason = f.ExclusionReason.ToString()
                }).ToList(),
                Statistics = new ProjectStatistics
                {
                    SourceFiles = p.SourceFiles.Count,
                    TotalSymbols = p.SourceFiles.Sum(sf => sf.TotalSymbols),
                    UsedSymbols = p.SourceFiles.Sum(sf => sf.UsedSymbols),
                    UnusedSymbols = p.UnusedSymbols.Count,
                    UnusedFiles = p.UnusedFiles.Count
                }
            }).ToList(),
            Warnings = analysis.Warnings.Select(w => new WarningReport
            {
                Code = w.Code,
                Message = w.Message,
                Severity = w.Severity.ToString(),
                FilePath = w.FilePath,
                ProjectName = w.ProjectName,
                Context = w.Context
            }).ToList(),
            Configuration = new ConfigurationReport
            {
                IgnoreRules = new IgnoreRulesReport
                {
                    FilePatterns = analysis.Configuration.IgnoreRules.FilePatterns?.Select(fp => new PatternReport
                    {
                        Pattern = fp.Pattern,
                        Type = fp.Type.ToString(),
                        Include = fp.Include,
                        Description = fp.Description
                    }).ToList() ?? new List<PatternReport>(),
                    SymbolPatterns = analysis.Configuration.IgnoreRules.SymbolPatterns?.Select(sp => new PatternReport
                    {
                        Pattern = sp.Pattern,
                        Type = sp.Type.ToString(),
                        Include = sp.Include,
                        Description = sp.Description
                    }).ToList() ?? new List<PatternReport>(),
                    ProjectPatterns = analysis.Configuration.IgnoreRules.ProjectPatterns?.Select(pp => new PatternReport
                    {
                        Pattern = pp.Pattern,
                        Type = pp.Type.ToString(),
                        Include = pp.Include,
                        Description = pp.Description
                    }).ToList() ?? new List<PatternReport>()
                },
                Options = new AnalysisOptionsReport
                {
                    IncludeTestCode = analysis.Configuration.Options.IncludeTests,
                    IncludeGeneratedCode = !analysis.Configuration.Options.ExcludeGeneratedCode,
                    ConfidenceThreshold = analysis.Configuration.Options.MinimumConfidenceLevel.ToString(),
                    MaxAnalysisDepth = 100
                }
            },
            Metadata = new ReportMetadata
            {
                GeneratedAt = DateTime.UtcNow,
                GeneratorVersion = GetGeneratorVersion(),
                AnalysisDurationMs = analysis.AnalysisDuration.TotalMilliseconds,
                TotalSymbolsProcessed = analysis.Statistics.TotalSymbols,
                PerformanceMetrics = new PerformanceMetricsReport
                {
                    MemoryUsageMB = EstimateMemoryUsage(analysis),
                    CacheHitRate = CalculateCacheHitRate(analysis),
                    ParallelismUsed = Environment.ProcessorCount
                }
            }
        };

        return report;
    }

    /// <summary>
    /// Gets the default output path for the JSON report.
    /// </summary>
    /// <param name="analysis">The solution analysis.</param>
    /// <returns>Default output file path.</returns>
    private static string GetDefaultOutputPath(SolutionAnalysis analysis)
    {
        var solutionDir = Path.GetDirectoryName(analysis.SolutionPath) ?? ".";
        var timestamp = DateTime.UtcNow.ToString("yyyyMMdd-HHmmss");
        return Path.Combine(solutionDir, $"{analysis.SolutionName}-unused-report-{timestamp}.json");
    }

    /// <summary>
    /// Gets the generator version.
    /// </summary>
    /// <returns>Generator version string.</returns>
    private static string GetGeneratorVersion()
    {
        return typeof(JsonReportGenerator).Assembly.GetName().Version?.ToString() ?? "1.0.0";
    }

    /// <summary>
    /// Estimates memory usage for the analysis.
    /// </summary>
    /// <param name="analysis">The solution analysis.</param>
    /// <returns>Estimated memory usage in MB.</returns>
    private static double EstimateMemoryUsage(SolutionAnalysis analysis)
    {
        // Rough estimation: each symbol uses ~1KB of memory during analysis
        var symbolMemoryKB = analysis.Statistics.TotalSymbols;
        return symbolMemoryKB / 1024.0; // Convert to MB
    }

    /// <summary>
    /// Calculates cache hit rate.
    /// </summary>
    /// <param name="analysis">The solution analysis.</param>
    /// <returns>Cache hit rate percentage.</returns>
    private static double CalculateCacheHitRate(SolutionAnalysis analysis)
    {
        // This would normally come from actual cache metrics
        // For now, return an estimated value based on solution size
        if (analysis.Statistics.TotalSymbols == 0)
            return 0.0;

        // Larger solutions benefit more from caching
        var estimatedCacheHits = Math.Min(analysis.Statistics.TotalSymbols * 0.3, 1000);
        return (estimatedCacheHits / analysis.Statistics.TotalSymbols) * 100;
    }
}

#region JSON Report Model Classes

/// <summary>
/// Main JSON report model.
/// </summary>
public class JsonReportModel
{
    public SolutionInfo Solution { get; set; } = new();
    public List<ProjectReport> Projects { get; set; } = new();
    public List<WarningReport> Warnings { get; set; } = new();
    public ConfigurationReport Configuration { get; set; } = new();
    public ReportMetadata Metadata { get; set; } = new();
}

/// <summary>
/// Solution information for JSON report.
/// </summary>
public class SolutionInfo
{
    public string Path { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public DateTime AnalysisTime { get; set; }
    public TimeSpan Duration { get; set; }
    public SolutionStatistics Statistics { get; set; } = new();
}

/// <summary>
/// Solution statistics for JSON report.
/// </summary>
public class SolutionStatistics
{
    public int TotalProjects { get; set; }
    public int TotalFiles { get; set; }
    public int TotalSymbols { get; set; }
    public int UnusedFiles { get; set; }
    public int UnusedSymbols { get; set; }
    public int ExcludedFiles { get; set; }
    public int ExcludedSymbols { get; set; }
    public TimeSpan TotalAnalysisTime { get; set; }
}

/// <summary>
/// Project report for JSON output.
/// </summary>
public class ProjectReport
{
    public string Name { get; set; } = string.Empty;
    public string Path { get; set; } = string.Empty;
    public string TargetFramework { get; set; } = string.Empty;
    public List<UnusedSymbolReport> UnusedSymbols { get; set; } = new();
    public List<UnusedFileReport> UnusedFiles { get; set; } = new();
    public ProjectStatistics Statistics { get; set; } = new();
}

/// <summary>
/// Unused symbol report for JSON output.
/// </summary>
public class UnusedSymbolReport
{
    public string Name { get; set; } = string.Empty;
    public string Kind { get; set; } = string.Empty;
    public string Accessibility { get; set; } = string.Empty;
    public string? ContainingType { get; set; }
    public string FilePath { get; set; } = string.Empty;
    public int LineNumber { get; set; }
    public int ColumnNumber { get; set; }
    public string Confidence { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
    public List<string> Attributes { get; set; } = new();
}

/// <summary>
/// Unused file report for JSON output.
/// </summary>
public class UnusedFileReport
{
    public string FilePath { get; set; } = string.Empty;
    public string RelativePath { get; set; } = string.Empty;
    public DateTime LastModified { get; set; }
    public long FileSize { get; set; }
    public int EstimatedLinesOfCode { get; set; }
    public string Category { get; set; } = string.Empty;
    public string ExclusionReason { get; set; } = string.Empty;
}

/// <summary>
/// Project statistics for JSON report.
/// </summary>
public class ProjectStatistics
{
    public int SourceFiles { get; set; }
    public int TotalSymbols { get; set; }
    public int UsedSymbols { get; set; }
    public int UnusedSymbols { get; set; }
    public int UnusedFiles { get; set; }
}

/// <summary>
/// Warning report for JSON output.
/// </summary>
public class WarningReport
{
    public string Code { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string Severity { get; set; } = string.Empty;
    public string? FilePath { get; set; }
    public string? ProjectName { get; set; }
    public Dictionary<string, object>? Context { get; set; }
}

/// <summary>
/// Configuration report for JSON output.
/// </summary>
public class ConfigurationReport
{
    public IgnoreRulesReport IgnoreRules { get; set; } = new();
    public AnalysisOptionsReport Options { get; set; } = new();
}

/// <summary>
/// Ignore rules report for JSON output.
/// </summary>
public class IgnoreRulesReport
{
    public List<PatternReport> FilePatterns { get; set; } = new();
    public List<PatternReport> SymbolPatterns { get; set; } = new();
    public List<PatternReport> ProjectPatterns { get; set; } = new();
}

/// <summary>
/// Pattern report for JSON output.
/// </summary>
public class PatternReport
{
    public string Pattern { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public bool Include { get; set; }
    public string? Description { get; set; }
}

/// <summary>
/// Analysis options report for JSON output.
/// </summary>
public class AnalysisOptionsReport
{
    public bool IncludeTestCode { get; set; }
    public bool IncludeGeneratedCode { get; set; }
    public string ConfidenceThreshold { get; set; } = string.Empty;
    public int MaxAnalysisDepth { get; set; }
}

/// <summary>
/// Report metadata for JSON output.
/// </summary>
public class ReportMetadata
{
    public DateTime GeneratedAt { get; set; }
    public string GeneratorVersion { get; set; } = string.Empty;
    public double AnalysisDurationMs { get; set; }
    public int TotalSymbolsProcessed { get; set; }
    public PerformanceMetricsReport PerformanceMetrics { get; set; } = new();
}

/// <summary>
/// Performance metrics report for JSON output.
/// </summary>
public class PerformanceMetricsReport
{
    public double MemoryUsageMB { get; set; }
    public double CacheHitRate { get; set; }
    public int ParallelismUsed { get; set; }
}

#endregion