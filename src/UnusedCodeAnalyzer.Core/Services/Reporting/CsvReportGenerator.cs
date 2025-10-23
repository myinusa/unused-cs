using System.Globalization;
using CsvHelper;
using Microsoft.Extensions.Logging;
using UnusedCodeAnalyzer.Core.Interfaces;
using UnusedCodeAnalyzer.Core.Models.Analysis;
using UnusedCodeAnalyzer.Core.Models.Configuration;
using UnusedCodeAnalyzer.Core.Models.Enums;
using UnusedCodeAnalyzer.Common.Logging;

namespace UnusedCodeAnalyzer.Core.Services.Reporting;

/// <summary>
/// Generates CSV format analysis reports.
/// </summary>
public class CsvReportGenerator : IReportGenerator
{
    private readonly ILogger<CsvReportGenerator> _logger;
    private readonly CultureInfo _cultureInfo;

    /// <summary>
    /// Initializes a new instance of the <see cref="CsvReportGenerator"/> class.
    /// </summary>
    /// <param name="logger">The logger.</param>
    public CsvReportGenerator(ILogger<CsvReportGenerator> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _cultureInfo = CultureInfo.InvariantCulture;
    }

    /// <summary>
    /// Generates a CSV format report.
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

        if (format != OutputFormat.Csv)
        {
            throw new ArgumentException($"This generator only supports CSV format, received: {format}", nameof(format));
        }

        try
        {
            _logger.LogInformation("Starting CSV report generation for solution: {SolutionName}", analysis.SolutionName);

            using var stringWriter = new StringWriter();
            using var csv = new CsvWriter(stringWriter, _cultureInfo);

            // Write summary section
            WriteSummarySection(csv, analysis);

            // Write unused symbols section
            WriteUnusedSymbolsSection(csv, analysis);

            // Write unused files section
            WriteUnusedFilesSection(csv, analysis);

            // Write project statistics section
            WriteProjectStatisticsSection(csv, analysis);

            csv.Flush();

            return stringWriter.ToString();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating CSV report for solution: {SolutionName}", analysis.SolutionName);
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

        if (format != OutputFormat.Csv)
        {
            errors.Add($"This generator only supports CSV format, received: {format}");
        }

        return errors;
    }

    /// <summary>
    /// Gets the supported output formats.
    /// </summary>
    /// <returns>Collection of supported output formats.</returns>
    public IEnumerable<OutputFormat> GetSupportedFormats()
    {
        yield return OutputFormat.Csv;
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
        // CSV doesn't support built-in compression, return original content
        return System.Text.Encoding.UTF8.GetBytes(reportContent);
    }

    /// <summary>
    /// Gets the recommended file extension for a format.
    /// </summary>
    /// <param name="format">The format.</param>
    /// <returns>The recommended file extension.</returns>
    public string GetRecommendedFileExtension(OutputFormat format)
    {
        return format == OutputFormat.Csv ? ".csv" : ".txt";
    }

    /// <summary>
    /// Writes the summary section to the CSV.
    /// </summary>
    private static void WriteSummarySection(
        CsvWriter csv,
        SolutionAnalysis analysis)
    {
        // Write section header
        csv.NextRecord();
        csv.WriteField("# SOLUTION SUMMARY");
        csv.NextRecord();

        // Write summary headers
        csv.WriteField("Metric");
        csv.WriteField("Value");
        csv.NextRecord();

        // Write summary data
        csv.WriteField("Solution Name");
        csv.WriteField(analysis.SolutionName);
        csv.NextRecord();

        csv.WriteField("Solution Path");
        csv.WriteField(analysis.SolutionPath);
        csv.NextRecord();

        csv.WriteField("Analysis Time");
        csv.WriteField(analysis.AnalysisTime.ToString("yyyy-MM-dd HH:mm:ss UTC"));
        csv.NextRecord();

        csv.WriteField("Analysis Duration");
        csv.WriteField(analysis.AnalysisDuration.TotalSeconds.ToString("F2", CultureInfo.InvariantCulture));
        csv.NextRecord();

        csv.WriteField("Total Projects");
        csv.WriteField(analysis.Statistics.TotalProjects);
        csv.NextRecord();

        csv.WriteField("Total Files");
        csv.WriteField(analysis.Statistics.TotalFiles);
        csv.NextRecord();

        csv.WriteField("Total Symbols");
        csv.WriteField(analysis.Statistics.TotalSymbols);
        csv.NextRecord();

        csv.WriteField("Unused Files");
        csv.WriteField(analysis.Statistics.UnusedFiles);
        csv.NextRecord();

        csv.WriteField("Unused Symbols");
        csv.WriteField(analysis.Statistics.UnusedSymbols);
        csv.NextRecord();

        csv.WriteField("Excluded Files");
        csv.WriteField(analysis.Statistics.ExcludedFiles);
        csv.NextRecord();

        csv.WriteField("Excluded Symbols");
        csv.WriteField(analysis.Statistics.ExcludedSymbols);
        csv.NextRecord();

        // Add empty row for separation
        csv.NextRecord();
        csv.NextRecord();
    }

    /// <summary>
    /// Writes the unused symbols section to the CSV.
    /// </summary>
    private static void WriteUnusedSymbolsSection(
        CsvWriter csv,
        SolutionAnalysis analysis)
    {
        // Write section header
        csv.WriteField("# UNUSED SYMBOLS");
        csv.NextRecord();

        // Write headers
        csv.WriteField("Project Name");
        csv.WriteField("Symbol Name");
        csv.WriteField("Symbol Kind");
        csv.WriteField("Line Number");
        csv.NextRecord();

        // Write unused symbols data
        foreach (var project in analysis.Projects)
        {
            foreach (var symbol in project.UnusedSymbols)
            {
                csv.WriteField(project.ProjectName);
                csv.WriteField(symbol.SymbolName);
                csv.WriteField(symbol.Kind.ToString());
                csv.WriteField(symbol.LineNumber);
                csv.NextRecord();
            }
        }

        // Add empty row for separation
        csv.NextRecord();
        csv.NextRecord();
    }

    /// <summary>
    /// Writes the unused files section to the CSV.
    /// </summary>
    private static void WriteUnusedFilesSection(
        CsvWriter csv,
        SolutionAnalysis analysis)
    {
        // Write section header
        csv.WriteField("# UNUSED FILES");
        csv.NextRecord();

        // Write headers
        csv.WriteField("Project Name");
        csv.WriteField("File Path");
        csv.WriteField("Estimated LOC");
        csv.NextRecord();

        // Write unused files data
        foreach (var project in analysis.Projects)
        {
            foreach (var file in project.UnusedFiles)
            {
                csv.WriteField(project.ProjectName);
                csv.WriteField(file.FilePath);
                csv.WriteField(file.EstimatedLinesOfCode);
                csv.NextRecord();
            }
        }

        // Add empty row for separation
        csv.NextRecord();
        csv.NextRecord();
    }

    /// <summary>
    /// Writes the project statistics section to the CSV.
    /// </summary>
    private static void WriteProjectStatisticsSection(
        CsvWriter csv,
        SolutionAnalysis analysis)
    {
        // Write section header
        csv.WriteField("# PROJECT STATISTICS");
        csv.NextRecord();

        // Write headers
        csv.WriteField("Project Name");
        csv.WriteField("Target Framework");
        csv.WriteField("Unused Symbols");
        csv.WriteField("Unused Files");
        csv.NextRecord();

        // Write project statistics data
        foreach (var project in analysis.Projects)
        {
            csv.WriteField(project.ProjectName);
            csv.WriteField(project.TargetFramework);
            csv.WriteField(project.UnusedSymbols.Count);
            csv.WriteField(project.UnusedFiles.Count);
            csv.NextRecord();
        }
    }

    /// <summary>
    /// Gets the default output path for the CSV report.
    /// </summary>
    /// <param name="analysis">The solution analysis.</param>
    /// <returns>Default output file path.</returns>
    private static string GetDefaultOutputPath(SolutionAnalysis analysis)
    {
        var solutionDir = Path.GetDirectoryName(analysis.SolutionPath) ?? ".";
        var timestamp = DateTime.UtcNow.ToString("yyyyMMdd-HHmmss");
        return Path.Combine(solutionDir, $"{analysis.SolutionName}-unused-report-{timestamp}.csv");
    }
}