using System.Xml;
using Microsoft.Extensions.Logging;
using UnusedCodeAnalyzer.Core.Interfaces;
using UnusedCodeAnalyzer.Core.Models.Analysis;
using UnusedCodeAnalyzer.Core.Models.Configuration;
using UnusedCodeAnalyzer.Core.Models.Enums;
using UnusedCodeAnalyzer.Common.Logging;

namespace UnusedCodeAnalyzer.Core.Services.Reporting;

/// <summary>
/// Generates XML format analysis reports.
/// </summary>
public class XmlReportGenerator : IReportGenerator
{
    private readonly ILogger<XmlReportGenerator> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="XmlReportGenerator"/> class.
    /// </summary>
    /// <param name="logger">The logger.</param>
    public XmlReportGenerator(ILogger<XmlReportGenerator> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Generates an XML format report.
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

        if (format != OutputFormat.Xml)
        {
            throw new ArgumentException($"This generator only supports XML format, received: {format}", nameof(format));
        }

        try
        {
            _logger.LogInformation("Starting XML report generation for solution: {SolutionName}", analysis.SolutionName);

            var settings = new XmlWriterSettings
            {
                Indent = true,
                IndentChars = "  ",
                Async = true,
                Encoding = System.Text.Encoding.UTF8
            };

            await using var stringWriter = new StringWriter();
            await using var xmlWriter = XmlWriter.Create(stringWriter, settings);

            // Start XML document
            await xmlWriter.WriteStartDocumentAsync();

            // Write root element
            await xmlWriter.WriteStartElementAsync(null, "UnusedCodeAnalysis", null);
            await xmlWriter.WriteAttributeStringAsync(null, "version", null, "1.0");
            await xmlWriter.WriteAttributeStringAsync(null, "generatedAt", null, DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ"));

            // Write solution information
            await WriteSolutionInfoAsync(xmlWriter, analysis, cancellationToken);

            // Write projects section
            await WriteProjectsSectionAsync(xmlWriter, analysis, cancellationToken);

            // Write statistics section
            await WriteStatisticsSectionAsync(xmlWriter, analysis, cancellationToken);

            // Write warnings section
            await WriteWarningsSectionAsync(xmlWriter, analysis, cancellationToken);

            // End root element
            await xmlWriter.WriteEndElementAsync();
            await xmlWriter.WriteEndDocumentAsync();
            await xmlWriter.FlushAsync();

            return stringWriter.ToString();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating XML report for solution: {SolutionName}", analysis.SolutionName);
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

        if (format != OutputFormat.Xml)
        {
            errors.Add($"This generator only supports XML format, received: {format}");
        }

        return errors;
    }

    /// <summary>
    /// Gets the supported output formats.
    /// </summary>
    /// <returns>Collection of supported output formats.</returns>
    public IEnumerable<OutputFormat> GetSupportedFormats()
    {
        yield return OutputFormat.Xml;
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
        // XML doesn't support built-in compression, return original content
        return System.Text.Encoding.UTF8.GetBytes(reportContent);
    }

    /// <summary>
    /// Gets the recommended file extension for a format.
    /// </summary>
    /// <param name="format">The format.</param>
    /// <returns>The recommended file extension.</returns>
    public string GetRecommendedFileExtension(OutputFormat format)
    {
        return format == OutputFormat.Xml ? ".xml" : ".txt";
    }

    /// <summary>
    /// Writes solution information to the XML.
    /// </summary>
    private async Task WriteSolutionInfoAsync(
        XmlWriter writer,
        SolutionAnalysis analysis,
        CancellationToken cancellationToken)
    {
        await writer.WriteStartElementAsync(null, "Solution", null);

        await writer.WriteElementStringAsync(null, "Name", null, analysis.SolutionName);
        await writer.WriteElementStringAsync(null, "Path", null, analysis.SolutionPath);
        await writer.WriteElementStringAsync(null, "AnalysisTime", null, analysis.AnalysisTime.ToString("yyyy-MM-ddTHH:mm:ssZ"));
        await writer.WriteElementStringAsync(null, "Duration", null, analysis.AnalysisDuration.TotalSeconds.ToString("F2", System.Globalization.CultureInfo.InvariantCulture));

        await writer.WriteStartElementAsync(null, "Statistics", null);
        await writer.WriteElementStringAsync(null, "TotalProjects", null, analysis.Statistics.TotalProjects.ToString());
        await writer.WriteElementStringAsync(null, "TotalFiles", null, analysis.Statistics.TotalFiles.ToString());
        await writer.WriteElementStringAsync(null, "TotalSymbols", null, analysis.Statistics.TotalSymbols.ToString());
        await writer.WriteElementStringAsync(null, "UnusedFiles", null, analysis.Statistics.UnusedFiles.ToString());
        await writer.WriteElementStringAsync(null, "UnusedSymbols", null, analysis.Statistics.UnusedSymbols.ToString());
        await writer.WriteElementStringAsync(null, "ExcludedFiles", null, analysis.Statistics.ExcludedFiles.ToString());
        await writer.WriteElementStringAsync(null, "ExcludedSymbols", null, analysis.Statistics.ExcludedSymbols.ToString());
        await writer.WriteEndElementAsync(); // Statistics

        await writer.WriteEndElementAsync(); // Solution
    }

    /// <summary>
    /// Writes the projects section to the XML.
    /// </summary>
    private async Task WriteProjectsSectionAsync(
        XmlWriter writer,
        SolutionAnalysis analysis,
        CancellationToken cancellationToken)
    {
        await writer.WriteStartElementAsync(null, "Projects", null);

        foreach (var project in analysis.Projects)
        {
            await writer.WriteStartElementAsync(null, "Project", null);
            await writer.WriteAttributeStringAsync(null, "name", null, project.ProjectName);
            await writer.WriteAttributeStringAsync(null, "targetFramework", null, project.TargetFramework);
            await writer.WriteAttributeStringAsync(null, "path", null, project.ProjectPath);

            // Write unused symbols
            if (project.UnusedSymbols.Any())
            {
                await writer.WriteStartElementAsync(null, "UnusedSymbols", null);

                foreach (var symbol in project.UnusedSymbols)
                {
                    await writer.WriteStartElementAsync(null, "Symbol", null);
                    await writer.WriteAttributeStringAsync(null, "name", null, symbol.SymbolName);
                    await writer.WriteAttributeStringAsync(null, "kind", null, symbol.Kind.ToString());
                    await writer.WriteAttributeStringAsync(null, "accessibility", null, symbol.Accessibility.ToString());
                    await writer.WriteAttributeStringAsync(null, "confidence", null, symbol.Confidence.ToString());
                    await writer.WriteAttributeStringAsync(null, "reason", null, symbol.Reason.ToString());

                    await writer.WriteElementStringAsync(null, "ContainingType", null, symbol.ContainingType ?? string.Empty);
                    await writer.WriteElementStringAsync(null, "FilePath", null, symbol.FilePath);
                    await writer.WriteElementStringAsync(null, "LineNumber", null, symbol.LineNumber.ToString());
                    await writer.WriteElementStringAsync(null, "ColumnNumber", null, symbol.ColumnNumber.ToString());

                    if (symbol.Attributes.Any())
                    {
                        await writer.WriteStartElementAsync(null, "Attributes", null);
                        foreach (var attribute in symbol.Attributes)
                        {
                            await writer.WriteElementStringAsync(null, "Attribute", null, attribute);
                        }
                        await writer.WriteEndElementAsync(); // Attributes
                    }

                    await writer.WriteEndElementAsync(); // Symbol
                }

                await writer.WriteEndElementAsync(); // UnusedSymbols
            }

            // Write unused files
            if (project.UnusedFiles.Any())
            {
                await writer.WriteStartElementAsync(null, "UnusedFiles", null);

                foreach (var file in project.UnusedFiles)
                {
                    await writer.WriteStartElementAsync(null, "File", null);
                    await writer.WriteAttributeStringAsync(null, "path", null, file.FilePath);
                    await writer.WriteAttributeStringAsync(null, "relativePath", null, file.RelativePath);
                    await writer.WriteAttributeStringAsync(null, "category", null, file.Category.ToString());
                    await writer.WriteAttributeStringAsync(null, "exclusionReason", null, file.ExclusionReason.ToString());

                    await writer.WriteElementStringAsync(null, "FileSize", null, file.FileSize.ToString());
                    await writer.WriteElementStringAsync(null, "EstimatedLinesOfCode", null, file.EstimatedLinesOfCode.ToString());
                    await writer.WriteElementStringAsync(null, "LastModified", null, file.LastModified.ToString("yyyy-MM-ddTHH:mm:ssZ"));

                    if (file.PotentialReferences.Any())
                    {
                        await writer.WriteStartElementAsync(null, "PotentialReferences", null);
                        foreach (var reference in file.PotentialReferences)
                        {
                            await writer.WriteElementStringAsync(null, "Reference", null, reference);
                        }
                        await writer.WriteEndElementAsync(); // PotentialReferences
                    }

                    await writer.WriteEndElementAsync(); // File
                }

                await writer.WriteEndElementAsync(); // UnusedFiles
            }

            await writer.WriteEndElementAsync(); // Project
        }

        await writer.WriteEndElementAsync(); // Projects
    }

    /// <summary>
    /// Writes the statistics section to the XML.
    /// </summary>
    private async Task WriteStatisticsSectionAsync(
        XmlWriter writer,
        SolutionAnalysis analysis,
        CancellationToken cancellationToken)
    {
        await writer.WriteStartElementAsync(null, "AnalysisStatistics", null);

        // Overall statistics
        await writer.WriteStartElementAsync(null, "Overall", null);
        await writer.WriteElementStringAsync(null, "TotalAnalysisTime", null, analysis.AnalysisDuration.TotalSeconds.ToString("F2", System.Globalization.CultureInfo.InvariantCulture));
        await writer.WriteElementStringAsync(null, "SymbolsPerSecond", null,
            (analysis.Statistics.TotalSymbols / Math.Max(analysis.AnalysisDuration.TotalSeconds, 0.001)).ToString("F2", System.Globalization.CultureInfo.InvariantCulture));
        await writer.WriteEndElementAsync(); // Overall

        // Project breakdown
        await writer.WriteStartElementAsync(null, "ProjectBreakdown", null);

        foreach (var project in analysis.Projects)
        {
            await writer.WriteStartElementAsync(null, "Project", null);
            await writer.WriteAttributeStringAsync(null, "name", null, project.ProjectName);

            var totalSymbols = project.SourceFiles.Sum(sf => sf.TotalSymbols);
            var usedSymbols = project.SourceFiles.Sum(sf => sf.UsedSymbols);
            var usageRate = totalSymbols > 0 ? (usedSymbols * 100.0 / totalSymbols) : 0.0;

            await writer.WriteElementStringAsync(null, "TotalSymbols", null, totalSymbols.ToString());
            await writer.WriteElementStringAsync(null, "UsedSymbols", null, usedSymbols.ToString());
            await writer.WriteElementStringAsync(null, "UnusedSymbols", null, project.UnusedSymbols.Count.ToString());
            await writer.WriteElementStringAsync(null, "UnusedFiles", null, project.UnusedFiles.Count.ToString());
            await writer.WriteElementStringAsync(null, "UsageRate", null, usageRate.ToString("F2", System.Globalization.CultureInfo.InvariantCulture));

            await writer.WriteEndElementAsync(); // Project
        }

        await writer.WriteEndElementAsync(); // ProjectBreakdown

        await writer.WriteEndElementAsync(); // AnalysisStatistics
    }

    /// <summary>
    /// Writes the warnings section to the XML.
    /// </summary>
    private async Task WriteWarningsSectionAsync(
        XmlWriter writer,
        SolutionAnalysis analysis,
        CancellationToken cancellationToken)
    {
        if (!analysis.Warnings.Any())
        {
            return;
        }

        await writer.WriteStartElementAsync(null, "Warnings", null);

        foreach (var warning in analysis.Warnings)
        {
            await writer.WriteStartElementAsync(null, "Warning", null);
            await writer.WriteAttributeStringAsync(null, "code", null, warning.Code);
            await writer.WriteAttributeStringAsync(null, "severity", null, warning.Severity.ToString());

            await writer.WriteElementStringAsync(null, "Message", null, warning.Message);

            if (!string.IsNullOrEmpty(warning.FilePath))
            {
                await writer.WriteElementStringAsync(null, "FilePath", null, warning.FilePath);
            }

            if (!string.IsNullOrEmpty(warning.ProjectName))
            {
                await writer.WriteElementStringAsync(null, "ProjectName", null, warning.ProjectName);
            }

            if (warning.Context?.Any() == true)
            {
                await writer.WriteStartElementAsync(null, "Context", null);
                foreach (var kvp in warning.Context)
                {
                    await writer.WriteStartElementAsync(null, "Item", null);
                    await writer.WriteAttributeStringAsync(null, "key", null, kvp.Key);
                    await writer.WriteStringAsync(kvp.Value?.ToString() ?? string.Empty);
                    await writer.WriteEndElementAsync(); // Item
                }
                await writer.WriteEndElementAsync(); // Context
            }

            await writer.WriteEndElementAsync(); // Warning
        }

        await writer.WriteEndElementAsync(); // Warnings
    }

    /// <summary>
    /// Gets the default output path for the XML report.
    /// </summary>
    /// <param name="analysis">The solution analysis.</param>
    /// <returns>Default output file path.</returns>
    private static string GetDefaultOutputPath(SolutionAnalysis analysis)
    {
        var solutionDir = Path.GetDirectoryName(analysis.SolutionPath) ?? ".";
        var timestamp = DateTime.UtcNow.ToString("yyyyMMdd-HHmmss");
        return Path.Combine(solutionDir, $"{analysis.SolutionName}-unused-report-{timestamp}.xml");
    }
}