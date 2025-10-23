using System;
using System.Collections.Generic;
using Microsoft.CodeAnalysis;
using UnusedCodeAnalyzer.Core.Interfaces;
using UnusedCodeAnalyzer.Core.Models.Analysis;

namespace UnusedCodeAnalyzer.Core.Services.Analysis;

/// <summary>
/// Minimal placeholder implementation of <see cref="ISymbolDiscoveryService"/>.
/// </summary>
public sealed class SymbolDiscoveryService : ISymbolDiscoveryService
{
    public Task<IEnumerable<ISymbol>> DiscoverProjectSymbolsAsync(
        Project project,
        CancellationToken cancellationToken = default)
    {
        IEnumerable<ISymbol> symbols = Array.Empty<ISymbol>();
        return Task.FromResult(symbols);
    }

    public Task<IEnumerable<ISymbol>> ExpandRelatedSymbolsAsync(
        ISymbol symbol,
        Solution solution,
        CancellationToken cancellationToken = default)
    {
        IEnumerable<ISymbol> symbols = Array.Empty<ISymbol>();
        return Task.FromResult(symbols);
    }

    public Task<SymbolLocation?> TryGetSymbolDeclarationAsync(
        ISymbol symbol,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult<SymbolLocation?>(null);
    }
}
