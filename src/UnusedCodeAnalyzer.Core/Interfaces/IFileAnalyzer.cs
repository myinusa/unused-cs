using Microsoft.CodeAnalysis;
using UnusedCodeAnalyzer.Core.Models.Analysis;
using UnusedCodeAnalyzer.Core.Models.Configuration;
using UnusedCodeAnalyzer.Core.Models.Enums;

namespace UnusedCodeAnalyzer.Core.Interfaces;

/// <summary>
/// Interface for analyzing individual source files.
/// </summary>
public interface IFileAnalyzer
{
    /// <summary>
    /// Analyzes a source file to identify unused symbols and overall file usage.
    /// </summary>
    /// <param name="document">The document representing the source file.</param>
    /// <param name="projectAnalysis">The project analysis containing the file.</param>
    /// <param name="configuration">The analysis configuration.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the analysis operation and contains the file analysis results.</returns>
    Task<SourceFileAnalysis> AnalyzeFileAsync(
        Document document,
        ProjectAnalysis projectAnalysis,
        AnalysisConfiguration configuration,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Determines if a file should be completely removed (unused).
    /// </summary>
    /// <param name="document">The document to analyze.</param>
    /// <param name="fileAnalysis">The analysis results for the file.</param>
    /// <param name="configuration">The analysis configuration.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the analysis operation and contains the unused file information if applicable.</returns>
    Task<UnusedFile?> DetermineIfUnusedFileAsync(
        Document document,
        SourceFileAnalysis fileAnalysis,
        AnalysisConfiguration configuration,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Determines if a file should be excluded from analysis.
    /// </summary>
    /// <param name="document">The document to check.</param>
    /// <param name="configuration">The analysis configuration.</param>
    /// <returns>True if the file should be excluded, along with the exclusion reason.</returns>
    (bool ShouldExclude, ExclusionReason Reason) ShouldExcludeFile(Document document, AnalysisConfiguration configuration);

    /// <summary>
    /// Categorizes a file based on its characteristics.
    /// </summary>
    /// <param name="document">The document to categorize.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the categorization operation and contains the file category.</returns>
    Task<FileCategory> CategorizeFileAsync(
        Document document,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets basic file statistics.
    /// </summary>
    /// <param name="document">The document to analyze.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the analysis operation and contains the file statistics.</returns>
    Task<FileStatistics> GetFileStatisticsAsync(
        Document document,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Extracts symbols from a source file.
    /// </summary>
    /// <param name="document">The document to extract symbols from.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the extraction operation and contains the collection of symbols in the file.</returns>
    Task<IEnumerable<ISymbol>> ExtractSymbolsFromFileAsync(
        Document document,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Estimates the complexity of analyzing a file.
    /// </summary>
    /// <param name="document">The document to analyze.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the estimation operation and contains the complexity score.</returns>
    Task<int> EstimateAnalysisComplexityAsync(
        Document document,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Represents basic statistics for a source file.
/// </summary>
public class FileStatistics
{
    /// <summary>
    /// Gets or sets the number of lines in the file.
    /// </summary>
    public int LineCount { get; set; }

    /// <summary>
    /// Gets or sets the number of characters in the file.
    /// </summary>
    public int CharacterCount { get; set; }

    /// <summary>
    /// Gets or sets the number of symbols in the file.
    /// </summary>
    public int SymbolCount { get; set; }

    /// <summary>
    /// Gets or sets the file size in bytes.
    /// </summary>
    public long FileSizeBytes { get; set; }

    /// <summary>
    /// Gets or sets the file extension.
    /// </summary>
    public string FileExtension { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets when the file was last modified.
    /// </summary>
    public DateTime LastModified { get; set; }

    /// <summary>
    /// Gets or sets whether the file appears to be generated.
    /// </summary>
    public bool IsGenerated { get; set; }

    /// <summary>
    /// Gets or sets whether the file appears to be a test file.
    /// </summary>
    public bool IsTestFile { get; set; }

    /// <summary>
    /// Gets or sets the estimated complexity score for analysis.
    /// </summary>
    public int ComplexityScore { get; set; }
}