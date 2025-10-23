using Microsoft.CodeAnalysis;
using UnusedCodeAnalyzer.Core.Models.Analysis;
using UnusedCodeAnalyzer.Core.Models.Configuration;
using UnusedCodeAnalyzer.Core.Models.Enums;

namespace UnusedCodeAnalyzer.Core.Interfaces;

/// <summary>
/// Interface for analyzing individual symbols to determine if they are unused.
/// </summary>
public interface ISymbolAnalyzer
{
    /// <summary>
    /// Analyzes a symbol to determine if it is unused.
    /// </summary>
    /// <param name="symbol">The symbol to analyze.</param>
    /// <param name="compilation">The compilation containing the symbol.</param>
    /// <param name="configuration">The analysis configuration.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the analysis operation and contains the unused symbol information if found.</returns>
    Task<UnusedSymbol?> AnalyzeSymbolAsync(
        ISymbol symbol,
        Compilation compilation,
        AnalysisConfiguration configuration,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Finds all references to a symbol across the solution.
    /// </summary>
    /// <param name="symbol">The symbol to find references for.</param>
    /// <param name="solution">The solution to search within.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the search operation and contains the collection of symbol references.</returns>
    Task<IEnumerable<SymbolReference>> FindReferencesAsync(
        ISymbol symbol,
        Solution solution,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Determines if a symbol is accessible for analysis based on configuration.
    /// </summary>
    /// <param name="symbol">The symbol to check.</param>
    /// <param name="configuration">The analysis configuration.</param>
    /// <returns>True if the symbol should be analyzed, false otherwise.</returns>
    bool ShouldAnalyzeSymbol(ISymbol symbol, AnalysisConfiguration configuration);

    /// <summary>
    /// Determines the reason why a symbol is considered unused.
    /// </summary>
    /// <param name="symbol">The symbol to analyze.</param>
    /// <param name="references">The found references to the symbol.</param>
    /// <param name="configuration">The analysis configuration.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the analysis operation and contains the symbol reason and confidence level.</returns>
    Task<(SymbolReason Reason, ConfidenceLevel Confidence)> DetermineSymbolReasonAsync(
        ISymbol symbol,
        IEnumerable<SymbolReference> references,
        AnalysisConfiguration configuration,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the location where a symbol is defined.
    /// </summary>
    /// <param name="symbol">The symbol to get the location for.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the operation and contains the symbol location information.</returns>
    Task<(string FilePath, int LineNumber, int ColumnNumber)> GetSymbolLocationAsync(
        ISymbol symbol,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Represents a reference to a symbol in the code.
/// </summary>
public class SymbolReference
{
    /// <summary>
    /// Gets or sets the file path where the reference is located.
    /// </summary>
    public string FilePath { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the line number of the reference.
    /// </summary>
    public int LineNumber { get; set; }

    /// <summary>
    /// Gets or sets the column number of the reference.
    /// </summary>
    public int ColumnNumber { get; set; }

    /// <summary>
    /// Gets or sets the project where the reference is located.
    /// </summary>
    public string ProjectName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the type of reference (e.g., direct, reflection, etc.).
    /// </summary>
    public SymbolReferenceType ReferenceType { get; set; }

    /// <summary>
    /// Gets or sets the context of the reference.
    /// </summary>
    public string Context { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets additional metadata about the reference.
    /// </summary>
    public Dictionary<string, object> Metadata { get; set; } = new();
}

/// <summary>
/// Represents the type of symbol reference.
/// </summary>
public enum SymbolReferenceType
{
    /// <summary>
    /// Direct code reference.
    /// </summary>
    Direct,

    /// <summary>
    /// Reference through reflection.
    /// </summary>
    Reflection,

    /// <summary>
    /// Reference through dependency injection.
    /// </summary>
    DependencyInjection,

    /// <summary>
    /// Reference through serialization.
    /// </summary>
    Serialization,

    /// <summary>
    /// Reference in test code.
    /// </summary>
    Test,

    /// <summary>
    /// Reference in generated code.
    /// </summary>
    Generated,

    /// <summary>
    /// Unknown reference type.
    /// </summary>
    Unknown
}