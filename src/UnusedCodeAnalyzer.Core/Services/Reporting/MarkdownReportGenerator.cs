using Microsoft.Extensions.Logging;
using UnusedCodeAnalyzer.Core.Interfaces;
using UnusedCodeAnalyzer.Core.Models.Analysis;
using UnusedCodeAnalyzer.Core.Models.Configuration;
using UnusedCodeAnalyzer.Core.Models.Enums;
using UnusedCodeAnalyzer.Common.Logging;

namespace UnusedCodeAnalyzer.Core.Services.Reporting;

/// <summary>
/// Generates Markdown format analysis reports.
/// </summary>
public class MarkdownReportGenerator : IReportGenerator
{
    private readonly ILogger<MarkdownReportGenerator> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="MarkdownReportGenerator"/> class.
    /// </summary>
    /// <param name="logger">The logger.</param>
    public MarkdownReportGenerator(ILogger<MarkdownReportGenerator> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Generates a Markdown format report.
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

        if (format != OutputFormat.Markdown)
        {
            throw new ArgumentException($"This generator only supports Markdown format, received: {format}", nameof(format));
        }

        try
        {
            _logger.LogInformation("Starting Markdown report generation for solution: {SolutionName}", analysis.SolutionName);

            var markdown = new System.Text.StringBuilder();

            // Write header
            markdown.AppendLine($"# Unused Code Analysis Report");
            markdown.AppendLine();
            markdown.AppendLine($"**Solution:** {analysis.SolutionName}");
            markdown.AppendLine($"**Analysis Date:** {analysis.AnalysisTime:yyyy-MM-dd HH:mm:ss UTC}");
            markdown.AppendLine($"**Analysis Duration:** {analysis.AnalysisDuration.TotalSeconds:F2} seconds");
            markdown.AppendLine();

            // Write summary
            markdown.AppendLine("## Summary");
            markdown.AppendLine();
            markdown.AppendLine($"- **Total Projects:** {analysis.Statistics.TotalProjects}");
            markdown.AppendLine($"- **Total Files:** {analysis.Statistics.TotalFiles}");
            markdown.AppendLine($"- **Total Symbols:** {analysis.Statistics.TotalSymbols}");
            markdown.AppendLine($"- **Unused Files:** {analysis.Statistics.UnusedFiles}");
            markdown.AppendLine($"- **Unused Symbols:** {analysis.Statistics.UnusedSymbols}");
            markdown.AppendLine();

            // Write project breakdown
            markdown.AppendLine("## Project Breakdown");
            markdown.AppendLine();

            foreach (var project in analysis.Projects.OrderByDescending(p => p.UnusedSymbols.Count + p.UnusedFiles.Count))
            {
                markdown.AppendLine($"### {project.ProjectName}");
                markdown.AppendLine();
                markdown.AppendLine($"- **Target Framework:** {project.TargetFramework}");
                markdown.AppendLine($"- **Unused Symbols:** {project.UnusedSymbols.Count}");
                markdown.AppendLine($"- **Unused Files:** {project.UnusedFiles.Count}");
                markdown.AppendLine();

                if (project.UnusedSymbols.Any())
                {
                    markdown.AppendLine("**Unused Symbols:**");
                    foreach (var symbol in project.UnusedSymbols.Take(10)) // Limit to top 10 for brevity
                    {
                        markdown.AppendLine($"- `{symbol.SymbolName}` ({symbol.Kind}, {symbol.LineNumber}:{symbol.ColumnNumber})");
                    }
                    if (project.UnusedSymbols.Count > 10)
                    {
                        markdown.AppendLine($"- ... and {project.UnusedSymbols.Count - 10} more");
                    }
                    markdown.AppendLine();
                }

                if (project.UnusedFiles.Any())
                {
                    markdown.AppendLine("**Unused Files:**");
                    foreach (var file in project.UnusedFiles.Take(5)) // Limit to top 5 for brevity
                    {
                        markdown.AppendLine($"- `{Path.GetFileName(file.FilePath)}` (~{file.EstimatedLinesOfCode} lines)");
                    }
                    if (project.UnusedFiles.Count > 5)
                    {
                        markdown.AppendLine($"- ... and {project.UnusedFiles.Count - 5} more");
                    }
                    markdown.AppendLine();
                }
            }

            return markdown.ToString();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating Markdown report for solution: {SolutionName}", analysis.SolutionName);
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

        if (format != OutputFormat.Markdown)
        {
            errors.Add($"This generator only supports Markdown format, received: {format}");
        }

        return errors;
    }

    /// <summary>
    /// Gets the supported output formats.
    /// </summary>
    /// <returns>Collection of supported output formats.</returns>
    public IEnumerable<OutputFormat> GetSupportedFormats()
    {
        yield return OutputFormat.Markdown;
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
        // Markdown doesn't support built-in compression, return original content
        return System.Text.Encoding.UTF8.GetBytes(reportContent);
    }

    /// <summary>
    /// Gets the recommended file extension for a format.
    /// </summary>
    /// <param name="format">The format.</param>
    /// <returns>The recommended file extension.</returns>
    public string GetRecommendedFileExtension(OutputFormat format)
    {
        return format == OutputFormat.Markdown ? ".md" : ".txt";
    }
}