using Microsoft.CodeAnalysis;
using UnusedCodeAnalyzer.Core.Models.Analysis;
using UnusedCodeAnalyzer.Core.Models.Configuration;
using UnusedCodeAnalyzer.Core.Models.Enums;

namespace UnusedCodeAnalyzer.Core.Interfaces;

/// <summary>
/// Analyzes individual symbols for usage and reference patterns.
/// </summary>
public interface ISymbolAnalyzer
{
    /// <summary>
    /// Determines if a symbol is unused within the solution.
    /// </summary>
    /// <param name="symbol">The symbol to analyze.</param>
    /// <param name="compilation">Compilation context.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Symbol usage analysis result.</returns>
    Task<SymbolUsageResult> AnalyzeSymbolUsageAsync(
        ISymbol symbol,
        Compilation compilation,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Finds all references to a symbol across the solution.
    /// </summary>
    /// <param name="symbol">The symbol to find references for.</param>
    /// <param name="solution">Solution context.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>All reference locations for the symbol.</returns>
    IAsyncEnumerable<ReferenceLocation> FindReferencesAsync(
        ISymbol symbol,
        Solution solution,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Determines if a symbol is accessed through reflection or other dynamic means.
    /// </summary>
    /// <param name="symbol">The symbol to check.</param>
    /// <param name="compilation">Compilation context.</param>
    /// <returns>True if symbol is dynamically accessed.</returns>
    Task<bool> IsDynamicallyAccessedAsync(ISymbol symbol, Compilation compilation);

    /// <summary>
    /// Determines if a symbol should be analyzed based on configuration and criteria.
    /// </summary>
    /// <param name="symbol">The symbol to check.</param>
    /// <param name="configuration">The analysis configuration.</param>
    /// <returns>True if the symbol should be analyzed, false otherwise.</returns>
    bool ShouldAnalyzeSymbol(ISymbol symbol, AnalysisConfiguration configuration);

    /// <summary>
    /// Gets the location where a symbol is defined.
    /// </summary>
    /// <param name="symbol">The symbol to get the location for.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the operation and contains the symbol location information.</returns>
    Task<(string FilePath, int LineNumber, int ColumnNumber)> GetSymbolLocationAsync(
        ISymbol symbol,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Calculates the confidence level for symbol usage analysis.
    /// </summary>
    /// <param name="symbol">The symbol to analyze.</param>
    /// <param name="references">The found references.</param>
    /// <param name="isDynamicallyAccessed">Whether the symbol is dynamically accessed.</param>
    /// <returns>The confidence level.</returns>
    ConfidenceLevel CalculateConfidenceLevel(
        ISymbol symbol,
        IEnumerable<ReferenceLocation> references,
        bool isDynamicallyAccessed);

    /// <summary>
    /// Determines the reason why a symbol is considered unused or used.
    /// </summary>
    /// <param name="symbol">The symbol to analyze.</param>
    /// <param name="references">The found references to the symbol.</param>
    /// <param name="isDynamicallyAccessed">Whether the symbol is dynamically accessed.</param>
    /// <returns>The symbol reason.</returns>
    SymbolReason DetermineSymbolReason(
        ISymbol symbol,
        IEnumerable<ReferenceLocation> references,
        bool isDynamicallyAccessed);
}
