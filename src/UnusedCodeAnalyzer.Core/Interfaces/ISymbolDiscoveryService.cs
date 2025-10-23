using Microsoft.CodeAnalysis;
using UnusedCodeAnalyzer.Core.Models.Analysis;

namespace UnusedCodeAnalyzer.Core.Interfaces;

/// <summary>
/// Provides discovery operations for locating symbols and their relationships within a solution.
/// </summary>
public interface ISymbolDiscoveryService
{
    /// <summary>
    /// Retrieves all symbols defined within the specified project.
    /// </summary>
    /// <param name="project">The project to inspect.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the discovery operation.</returns>
    Task<IEnumerable<ISymbol>> DiscoverProjectSymbolsAsync(
        Project project,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves symbols related to the provided symbol.
    /// </summary>
    /// <param name="symbol">The symbol to expand.</param>
    /// <param name="solution">The solution that contains the symbol.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the discovery operation.</returns>
    Task<IEnumerable<ISymbol>> ExpandRelatedSymbolsAsync(
        ISymbol symbol,
        Solution solution,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Attempts to locate the declaration information for the specified symbol.
    /// </summary>
    /// <param name="symbol">The symbol to locate.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the discovery operation and contains location details when available.</returns>
    Task<SymbolLocation?> TryGetSymbolDeclarationAsync(
        ISymbol symbol,
        CancellationToken cancellationToken = default);
}
