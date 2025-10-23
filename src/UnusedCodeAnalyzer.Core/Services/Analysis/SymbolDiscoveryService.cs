using Microsoft.CodeAnalysis;
using Microsoft.Extensions.Logging;
using UnusedCodeAnalyzer.Core.Interfaces;
using UnusedCodeAnalyzer.Common.Logging;

namespace UnusedCodeAnalyzer.Core.Services.Analysis;

/// <summary>
/// Service for discovering and cataloging symbols across projects and solutions.
/// </summary>
public class SymbolDiscoveryService : ISymbolDiscoveryService
{
    private readonly ILogger<SymbolDiscoveryService> _logger;
    private readonly ISemanticAnalyzer _semanticAnalyzer;

    /// <summary>
    /// Initializes a new instance of the <see cref="SymbolDiscoveryService"/> class.
    /// </summary>
    /// <param name="logger">The logger.</param>
    /// <param name="semanticAnalyzer">The semantic analyzer service.</param>
    public SymbolDiscoveryService(
        ILogger<SymbolDiscoveryService> logger,
        ISemanticAnalyzer semanticAnalyzer)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _semanticAnalyzer = semanticAnalyzer ?? throw new ArgumentNullException(nameof(semanticAnalyzer));
    }

    /// <summary>
    /// Discovers all symbols in a project.
    /// </summary>
    /// <param name="project">The project to analyze.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the discovery operation and contains all symbols.</returns>
    public async Task<IEnumerable<ISymbol>> DiscoverSymbolsAsync(
        Project project,
        CancellationToken cancellationToken = default)
    {
        if (project == null)
        {
            throw new ArgumentNullException(nameof(project));
        }

        var allSymbols = new List<ISymbol>();

        try
        {
            _logger.LogDebug("Discovering symbols in project: {ProjectName}", project.Name);

            var documents = project.Documents.Where(doc =>
                doc.FilePath != null &&
                doc.FilePath.EndsWith(".cs", StringComparison.OrdinalIgnoreCase));

            _logger.LogDebug("Processing {DocumentCount} documents in project: {ProjectName}", documents.Count(), project.Name);

            // Process documents in parallel (with reasonable limits)
            var semaphore = new SemaphoreSlim(Environment.ProcessorCount, Environment.ProcessorCount);
            var tasks = documents.Select(async document =>
            {
                await semaphore.WaitAsync(cancellationToken);
                try
                {
                    var symbols = await ExtractSymbolsFromDocumentAsync(document, cancellationToken);
                    return symbols;
                }
                finally
                {
                    semaphore.Release();
                }
            });

            var documentSymbols = await Task.WhenAll(tasks);

            // Flatten and deduplicate symbols
            foreach (var symbols in documentSymbols)
            {
                allSymbols.AddRange(symbols);
            }

            var uniqueSymbols = DeduplicateSymbols(allSymbols);

            _logger.LogDebug(
                "Discovered {SymbolCount} unique symbols in project: {ProjectName}",
                uniqueSymbols.Count,
                project.Name);

            return uniqueSymbols;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error discovering symbols in project: {ProjectName}", project.Name);
            throw;
        }
    }

    /// <summary>
    /// Finds all symbols of a specific kind in a project.
    /// </summary>
    /// <typeparam name="TSymbol">The type of symbol to find.</typeparam>
    /// <param name="project">The project to search.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the search operation and contains the found symbols.</returns>
    public async Task<IEnumerable<TSymbol>> FindSymbolsAsync<TSymbol>(
        Project project,
        CancellationToken cancellationToken = default)
        where TSymbol : class, ISymbol
    {
        var allSymbols = await DiscoverSymbolsAsync(project, cancellationToken);
        return allSymbols.OfType<TSymbol>();
    }

    /// <summary>
    /// Gets symbols with specific accessibility in a project.
    /// </summary>
    /// <param name="project">The project to search.</param>
    /// <param name="accessibility">The accessibility level to filter by.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the search operation and contains the found symbols.</returns>
    public async Task<IEnumerable<ISymbol>> GetSymbolsByAccessibilityAsync(
        Project project,
        Core.Models.Enums.Accessibility accessibility,
        CancellationToken cancellationToken = default)
    {
        var allSymbols = await DiscoverSymbolsAsync(project, cancellationToken);
        return allSymbols.Where(symbol =>
            _semanticAnalyzer.GetAccessibility(symbol) == accessibility);
    }

    /// <summary>
    /// Gets symbols of specific kinds in a project.
    /// </summary>
    /// <param name="project">The project to search.</param>
    /// <param name="symbolKinds">The symbol kinds to filter by.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the search operation and contains the found symbols.</returns>
    public async Task<IEnumerable<ISymbol>> GetSymbolsByKindsAsync(
        Project project,
        IEnumerable<Core.Models.Enums.SymbolKind> symbolKinds,
        CancellationToken cancellationToken = default)
    {
        var kindSet = symbolKinds.ToHashSet();
        var allSymbols = await DiscoverSymbolsAsync(project, cancellationToken);
        return allSymbols.Where(symbol =>
            kindSet.Contains(_semanticAnalyzer.GetSymbolKind(symbol)));
    }

    /// <summary>
    /// Creates a symbol index for fast lookups.
    /// </summary>
    /// <param name="project">The project to create an index for.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the indexing operation and contains the symbol index.</returns>
    public async Task<SymbolIndex> CreateSymbolIndexAsync(
        Project project,
        CancellationToken cancellationToken = default)
    {
        if (project == null)
        {
            throw new ArgumentNullException(nameof(project));
        }

        var symbols = await DiscoverSymbolsAsync(project, cancellationToken);

        _logger.LogDebug("Creating symbol index for project: {ProjectName}", project.Name);

        var index = new SymbolIndex();

        foreach (var symbol in symbols)
        {
            var kind = _semanticAnalyzer.GetSymbolKind(symbol);
            var accessibility = _semanticAnalyzer.GetAccessibility(symbol);

            index.AddSymbol(symbol, kind, accessibility);

            // Index by fully qualified name
            if (!string.IsNullOrEmpty(symbol.GetDocumentationCommentId()))
            {
                index.AddSymbolByName(symbol);
            }

            // Index by containing type
            if (symbol.ContainingType != null)
            {
                index.AddSymbolByContainingType(symbol);
            }
        }

        _logger.LogDebug(
            "Created symbol index with {SymbolCount} symbols for project: {ProjectName}",
            index.TotalSymbols,
            project.Name);

        return index;
    }

    /// <summary>
    /// Determines if a symbol should be analyzed based on criteria.
    /// </summary>
    /// <param name="symbol">The symbol to check.</param>
    /// <param name="minAccessibility">The minimum accessibility level.</param>
    /// <param name="includeConstructors">Whether to include constructors.</param>
    /// <returns>True if the symbol should be analyzed.</returns>
    public bool ShouldAnalyzeSymbol(
        ISymbol symbol,
        Core.Models.Enums.Accessibility minAccessibility,
        bool includeConstructors)
    {
        if (symbol == null)
        {
            return false;
        }

        var accessibility = _semanticAnalyzer.GetAccessibility(symbol);
        var kind = _semanticAnalyzer.GetSymbolKind(symbol);

        // Check accessibility filter
        if (accessibility < minAccessibility)
        {
            return false;
        }

        // Check constructor filter
        if (kind == Core.Models.Enums.SymbolKind.Constructor && !includeConstructors)
        {
            return false;
        }

        // Skip compiler-generated symbols
        if (symbol.IsImplicitlyDeclared)
        {
            return false;
        }

        // Skip symbols from generated files
        if (symbol.Locations.Any(loc => loc.IsInSource &&
            loc.GetLineSpan().Path.EndsWith(".g.cs", StringComparison.OrdinalIgnoreCase)))
        {
            return false;
        }

        // Skip property accessors and event accessors
        if (symbol is IMethodSymbol method &&
            (method.IsPropertyAccessor() || method.IsEventAccessor()))
        {
            return false;
        }

        return true;
    }

    /// <summary>
    /// Extracts symbols from a document.
    /// </summary>
    /// <param name="document">The document to extract symbols from.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the extraction operation and contains the symbols.</returns>
    private async Task<IEnumerable<ISymbol>> ExtractSymbolsFromDocumentAsync(
        Document document,
        CancellationToken cancellationToken)
    {
        try
        {
            return await _semanticAnalyzer.ExtractSymbolsAsync(document, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error extracting symbols from document: {DocumentPath}", document.FilePath);
            return Enumerable.Empty<ISymbol>();
        }
    }

    /// <summary>
    /// Removes duplicate symbols from a collection.
    /// </summary>
    /// <param name="symbols">The symbols to deduplicate.</param>
    /// <returns>The deduplicated symbols.</returns>
    private static IEnumerable<ISymbol> DeduplicateSymbols(IEnumerable<ISymbol> symbols)
    {
        return symbols
            .GroupBy(s => s.GetDocumentationCommentId())
            .Select(g => g.First())
            .ToList();
    }
}

/// <summary>
/// Interface for symbol discovery operations.
/// </summary>
public interface ISymbolDiscoveryService
{
    /// <summary>
    /// Discovers all symbols in a project.
    /// </summary>
    /// <param name="project">The project to analyze.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the discovery operation and contains all symbols.</returns>
    Task<IEnumerable<ISymbol>> DiscoverSymbolsAsync(Project project, CancellationToken cancellationToken = default);

    /// <summary>
    /// Finds all symbols of a specific kind in a project.
    /// </summary>
    /// <typeparam name="TSymbol">The type of symbol to find.</typeparam>
    /// <param name="project">The project to search.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the search operation and contains the found symbols.</returns>
    Task<IEnumerable<TSymbol>> FindSymbolsAsync<TSymbol>(Project project, CancellationToken cancellationToken = default)
        where TSymbol : class, ISymbol;

    /// <summary>
    /// Gets symbols with specific accessibility in a project.
    /// </summary>
    /// <param name="project">The project to search.</param>
    /// <param name="accessibility">The accessibility level to filter by.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the search operation and contains the found symbols.</returns>
    Task<IEnumerable<ISymbol>> GetSymbolsByAccessibilityAsync(
        Project project,
        Core.Models.Enums.Accessibility accessibility,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets symbols of specific kinds in a project.
    /// </summary>
    /// <param name="project">The project to search.</param>
    /// <param name="symbolKinds">The symbol kinds to filter by.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the search operation and contains the found symbols.</returns>
    Task<IEnumerable<ISymbol>> GetSymbolsByKindsAsync(
        Project project,
        IEnumerable<Core.Models.Enums.SymbolKind> symbolKinds,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates a symbol index for fast lookups.
    /// </summary>
    /// <param name="project">The project to create an index for.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the indexing operation and contains the symbol index.</returns>
    Task<SymbolIndex> CreateSymbolIndexAsync(Project project, CancellationToken cancellationToken = default);

    /// <summary>
    /// Determines if a symbol should be analyzed based on criteria.
    /// </summary>
    /// <param name="symbol">The symbol to check.</param>
    /// <param name="minAccessibility">The minimum accessibility level.</param>
    /// <param name="includeConstructors">Whether to include constructors.</param>
    /// <returns>True if the symbol should be analyzed.</returns>
    bool ShouldAnalyzeSymbol(
        ISymbol symbol,
        Core.Models.Enums.Accessibility minAccessibility,
        bool includeConstructors);
}