using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.MSBuild;
using UnusedCodeAnalyzer.Core.Services.Analysis;

namespace UnusedCodeAnalyzer.Core.Interfaces;

/// <summary>
/// Interface for loading and managing MSBuild workspaces and solutions.
/// </summary>
public interface IWorkspaceLoader : IDisposable
{
    /// <summary>
    /// Loads a solution into an MSBuild workspace.
    /// </summary>
    /// <param name="solutionPath">The path to the .sln file.</param>
    /// <param name="properties">Optional MSBuild properties.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the loading operation and contains the workspace and solution.</returns>
    Task<(MSBuildWorkspace Workspace, Solution Solution)> LoadSolutionAsync(
        string solutionPath,
        IDictionary<string, string>? properties = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets information about projects in a solution without loading the full solution.
    /// </summary>
    /// <param name="solutionPath">The path to the .sln file.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the operation and contains project information.</returns>
    Task<IEnumerable<SolutionProjectInfo>> GetSolutionProjectInfoAsync(
        string solutionPath,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Validates that a solution can be loaded.
    /// </summary>
    /// <param name="solutionPath">The path to the .sln file.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the validation operation and contains validation errors.</returns>
    Task<List<string>> ValidateSolutionAsync(
        string solutionPath,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the current workspace.
    /// </summary>
    /// <returns>The current MSBuild workspace.</returns>
    MSBuildWorkspace? GetCurrentWorkspace();

    /// <summary>
    /// Clears the current workspace and releases resources.
    /// </summary>
    void ClearWorkspace();
}