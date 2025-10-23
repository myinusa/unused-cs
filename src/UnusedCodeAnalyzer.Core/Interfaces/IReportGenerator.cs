using UnusedCodeAnalyzer.Core.Models.Analysis;
using UnusedCodeAnalyzer.Core.Models.Configuration;
using UnusedCodeAnalyzer.Core.Models.Enums;

namespace UnusedCodeAnalyzer.Core.Interfaces;

/// <summary>
/// Interface for generating analysis reports in different formats.
/// </summary>
public interface IReportGenerator
{
    /// <summary>
    /// Generates a report in the specified format.
    /// </summary>
    /// <param name="analysis">The analysis results to report.</param>
    /// <param name="outputConfiguration">The output configuration.</param>
    /// <param name="format">The format to generate.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the report generation operation and contains the report content.</returns>
    Task<string> GenerateReportAsync(
        SolutionAnalysis analysis,
        OutputConfiguration outputConfiguration,
        OutputFormat format,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Generates a report and writes it to a file.
    /// </summary>
    /// <param name="analysis">The analysis results to report.</param>
    /// <param name="outputPath">The path where the report should be written.</param>
    /// <param name="outputConfiguration">The output configuration.</param>
    /// <param name="format">The format to generate.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the report generation operation.</returns>
    Task GenerateReportToFileAsync(
        SolutionAnalysis analysis,
        string outputPath,
        OutputConfiguration outputConfiguration,
        OutputFormat format,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Validates that a report can be generated in the specified format.
    /// </summary>
    /// <param name="format">The format to validate.</param>
    /// <param name="outputConfiguration">The output configuration.</param>
    /// <returns>A list of validation errors, empty if valid.</returns>
    List<string> ValidateReportGeneration(OutputFormat format, OutputConfiguration outputConfiguration);

    /// <summary>
    /// Gets the supported output formats.
    /// </summary>
    /// <returns>A collection of supported output formats.</returns>
    IEnumerable<OutputFormat> GetSupportedFormats();

    /// <summary>
    /// Estimates the size of the generated report.
    /// </summary>
    /// <param name="analysis">The analysis results.</param>
    /// <param name="format">The format to generate.</param>
    /// <param name="outputConfiguration">The output configuration.</param>
    /// <returns>The estimated size in bytes.</returns>
    Task<long> EstimateReportSizeAsync(
        SolutionAnalysis analysis,
        OutputFormat format,
        OutputConfiguration outputConfiguration);

    /// <summary>
    /// Gets a preview of the report (first few lines/characters).
    /// </summary>
    /// <param name="analysis">The analysis results.</param>
    /// <param name="format">The format to generate.</param>
    /// <param name="outputConfiguration">The output configuration.</param>
    /// <param name="previewLength">The maximum length of the preview.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the preview generation operation and contains the preview content.</returns>
    Task<string> GetReportPreviewAsync(
        SolutionAnalysis analysis,
        OutputFormat format,
        OutputConfiguration outputConfiguration,
        int previewLength = 1000,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Compresses a report if the format supports it.
    /// </summary>
    /// <param name="reportContent">The report content to compress.</param>
    /// <param name="format">The original format.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the compression operation and contains the compressed content.</returns>
    Task<byte[]> CompressReportAsync(
        string reportContent,
        OutputFormat format,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the recommended file extension for a format.
    /// </summary>
    /// <param name="format">The format.</param>
    /// <returns>The recommended file extension.</returns>
    string GetRecommendedFileExtension(OutputFormat format);
}

/// <summary>
/// Represents the result of a report generation operation.
/// </summary>
public class ReportGenerationResult
{
    /// <summary>
    /// Gets or sets whether the report was generated successfully.
    /// </summary>
    public bool Success { get; set; }

    /// <summary>
    /// Gets or sets the generated report content.
    /// </summary>
    public string? Content { get; set; }

    /// <summary>
    /// Gets or sets the file path where the report was written.
    /// </summary>
    public string? FilePath { get; set; }

    /// <summary>
    /// Gets or sets the format of the generated report.
    /// </summary>
    public OutputFormat Format { get; set; }

    /// <summary>
    /// Gets or sets the size of the generated report in bytes.
    /// </summary>
    public long SizeBytes { get; set; }

    /// <summary>
    /// Gets or sets the time taken to generate the report.
    /// </summary>
    public TimeSpan GenerationTime { get; set; }

    /// <summary>
    /// Gets or sets any warnings generated during report generation.
    /// </summary>
    public List<string> Warnings { get; set; } = new();

    /// <summary>
    /// Gets or sets any errors that occurred during report generation.
    /// </summary>
    public List<string> Errors { get; set; } = new();

    /// <summary>
    /// Gets or sets additional metadata about the report generation.
    /// </summary>
    public Dictionary<string, object> Metadata { get; set; } = new();

    /// <summary>
    /// Gets whether there were any issues during report generation.
    /// </summary>
    public bool HasIssues => Warnings.Any() || Errors.Any();
}