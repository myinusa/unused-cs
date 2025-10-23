using UnusedCodeAnalyzer.Core.Models.Analysis;
using UnusedCodeAnalyzer.Core.Models.Configuration;

namespace UnusedCodeAnalyzer.Core.Interfaces;

/// <summary>
/// Interface for analyzing .NET solutions to identify unused code and files.
/// </summary>
public interface ISolutionAnalyzer
{
    /// <summary>
    /// Analyzes a solution to identify unused code and files.
    /// </summary>
    /// <param name="solutionPath">The path to the .sln file.</param>
    /// <param name="configuration">The analysis configuration.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the analysis operation and contains the solution analysis results.</returns>
    Task<SolutionAnalysis> AnalyzeSolutionAsync(
        string solutionPath,
        AnalysisConfiguration configuration,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Validates that a solution can be analyzed.
    /// </summary>
    /// <param name="solutionPath">The path to the .sln file.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the validation operation and contains a list of validation errors.</returns>
    Task<List<string>> ValidateSolutionAsync(
        string solutionPath,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the projects in a solution without performing full analysis.
    /// </summary>
    /// <param name="solutionPath">The path to the .sln file.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the operation and contains a list of project paths.</returns>
    Task<List<string>> GetSolutionProjectsAsync(
        string solutionPath,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Estimates the analysis time for a solution.
    /// </summary>
    /// <param name="solutionPath">The path to the .sln file.</param>
    /// <param name="configuration">The analysis configuration.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the estimation operation and contains the estimated duration.</returns>
    Task<TimeSpan> EstimateAnalysisTimeAsync(
        string solutionPath,
        AnalysisConfiguration configuration,
        CancellationToken cancellationToken = default);
}