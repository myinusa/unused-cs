using System.Collections.Generic;
using Microsoft.CodeAnalysis;
using UnusedCodeAnalyzer.Core.Interfaces;
using UnusedCodeAnalyzer.Core.Models.Analysis;
using UnusedCodeAnalyzer.Core.Models.Configuration;
using UnusedCodeAnalyzer.Core.Models.Enums;

namespace UnusedCodeAnalyzer.Core.Services.Analysis;

/// <summary>
/// Minimal placeholder implementation of <see cref="ISymbolAnalyzer"/> so the project can compile
/// while the production analyzer is under development.
/// </summary>
public sealed class SymbolAnalyzer : ISymbolAnalyzer
{
    public Task<SymbolUsageResult> AnalyzeSymbolUsageAsync(
        ISymbol symbol,
        Compilation compilation,
        CancellationToken cancellationToken = default)
    {
        var result = new SymbolUsageResult
        {
            IsUsed = false,
            Reason = SymbolReason.NoReferences,
            Confidence = ConfidenceLevel.Low,
            DynamicAccessConfidence = ConfidenceLevel.Low
        };

        result.AddNote("Placeholder analyzer - detailed analysis not yet implemented.");
        result.Metadata["IsPlaceholder"] = true;

        return Task.FromResult(result);
    }

    public async IAsyncEnumerable<ReferenceLocation> FindReferencesAsync(
        ISymbol symbol,
        Solution solution,
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        await Task.CompletedTask;
        yield break;
    }

    public Task<bool> IsDynamicallyAccessedAsync(ISymbol symbol, Compilation compilation)
    {
        return Task.FromResult(false);
    }

    public bool ShouldAnalyzeSymbol(ISymbol symbol, AnalysisConfiguration configuration)
    {
        return symbol != null;
    }

    public Task<(string FilePath, int LineNumber, int ColumnNumber)> GetSymbolLocationAsync(
        ISymbol symbol,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult((string.Empty, 0, 0));
    }

    public ConfidenceLevel CalculateConfidenceLevel(
        ISymbol symbol,
        IEnumerable<ReferenceLocation> references,
        bool isDynamicallyAccessed)
    {
        return ConfidenceLevel.Low;
    }

    public SymbolReason DetermineSymbolReason(
        ISymbol symbol,
        IEnumerable<ReferenceLocation> references,
        bool isDynamicallyAccessed)
    {
        return SymbolReason.NoReferences;
    }
}
