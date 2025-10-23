using Microsoft.CodeAnalysis;
using UnusedCodeAnalyzer.Core.Models.Analysis;
using UnusedCodeAnalyzer.Core.Models.Configuration;

namespace UnusedCodeAnalyzer.Core.Interfaces;

/// <summary>
/// Interface for analyzing individual projects within a solution.
/// </summary>
public interface IProjectAnalyzer
{
    /// <summary>
    /// Analyzes a project to identify unused code and files.
    /// </summary>
    /// <param name="project">The Roslyn project to analyze.</param>
    /// <param name="configuration">The analysis configuration.</param>
    /// <param name="solution">The solution containing the project.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the analysis operation and contains the project analysis results.</returns>
    Task<ProjectAnalysis> AnalyzeProjectAsync(
        Project project,
        AnalysisConfiguration configuration,
        Solution solution,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Extracts all symbols from a project.
    /// </summary>
    /// <param name="project">The Roslyn project to extract symbols from.</param>
    /// <param name="configuration">The analysis configuration.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the extraction operation and contains the collection of symbols.</returns>
    Task<IEnumerable<ISymbol>> ExtractSymbolsAsync(
        Project project,
        AnalysisConfiguration configuration,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the source files in a project.
    /// </summary>
    /// <param name="project">The Roslyn project to get files from.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the operation and contains the collection of source files.</returns>
    Task<IEnumerable<Document>> GetProjectDocumentsAsync(
        Project project,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Validates that a project can be analyzed.
    /// </summary>
    /// <param name="project">The Roslyn project to validate.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the validation operation and contains a list of validation errors.</returns>
    Task<List<string>> ValidateProjectAsync(
        Project project,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets project-specific analysis statistics.
    /// </summary>
    /// <param name="project">The Roslyn project.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the operation and contains the project statistics.</returns>
    Task<ProjectStatistics> GetProjectStatisticsAsync(
        Project project,
        CancellationToken cancellationToken = default);
}