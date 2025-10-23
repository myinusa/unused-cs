using Microsoft.CodeAnalysis;
using CoreModels = UnusedCodeAnalyzer.Core.Models.Enums;

namespace UnusedCodeAnalyzer.Core.Services.Analysis;

/// <summary>
/// Provides fast lookup capabilities for symbols in a project.
/// </summary>
public class SymbolIndex
{
    private readonly Dictionary<CoreModels.SymbolKind, List<ISymbol>> _symbolsByKind;
    private readonly Dictionary<CoreModels.Accessibility, List<ISymbol>> _symbolsByAccessibility;
    private readonly Dictionary<string, ISymbol> _symbolsByName;
    private readonly Dictionary<ISymbol, List<ISymbol>> _symbolsByContainingType;

    /// <summary>
    /// Initializes a new instance of the <see cref="SymbolIndex"/> class.
    /// </summary>
    public SymbolIndex()
    {
        _symbolsByKind = new Dictionary<CoreModels.SymbolKind, List<ISymbol>>();
        _symbolsByAccessibility = new Dictionary<CoreModels.Accessibility, List<ISymbol>>();
        _symbolsByName = new Dictionary<string, ISymbol>();
        _symbolsByContainingType = new Dictionary<ISymbol, List<ISymbol>>();

        // Initialize collections for all enum values
        foreach (CoreModels.SymbolKind kind in Enum.GetValues(typeof(CoreModels.SymbolKind)))
        {
            _symbolsByKind[kind] = new List<ISymbol>();
        }

        foreach (CoreModels.Accessibility accessibility in Enum.GetValues(typeof(CoreModels.Accessibility)))
        {
            _symbolsByAccessibility[accessibility] = new List<ISymbol>();
        }
    }

    /// <summary>
    /// Gets the total number of symbols in the index.
    /// </summary>
    public int TotalSymbols { get; private set; }

    /// <summary>
    /// Adds a symbol to the index.
    /// </summary>
    /// <param name="symbol">The symbol to add.</param>
    /// <param name="kind">The symbol kind.</param>
    /// <param name="accessibility">The symbol accessibility.</param>
    public void AddSymbol(ISymbol symbol, CoreModels.SymbolKind kind, CoreModels.Accessibility accessibility)
    {
        if (symbol == null)
        {
            return;
        }

        _symbolsByKind[kind].Add(symbol);
        _symbolsByAccessibility[accessibility].Add(symbol);
        TotalSymbols++;
    }

    /// <summary>
    /// Adds a symbol to the name-based index.
    /// </summary>
    /// <param name="symbol">The symbol to add.</param>
    public void AddSymbolByName(ISymbol symbol)
    {
        if (symbol == null)
        {
            return;
        }

        var documentationId = symbol.GetDocumentationCommentId();
        if (!string.IsNullOrEmpty(documentationId))
        {
            _symbolsByName[documentationId] = symbol;
        }
    }

    /// <summary>
    /// Adds a symbol to the containing type index.
    /// </summary>
    /// <param name="symbol">The symbol to add.</param>
    public void AddSymbolByContainingType(ISymbol symbol)
    {
        if (symbol?.ContainingType != null)
        {
            if (!_symbolsByContainingType.TryGetValue(symbol.ContainingType, out var symbols))
            {
                symbols = new List<ISymbol>();
                _symbolsByContainingType[symbol.ContainingType] = symbols;
            }
            symbols.Add(symbol);
        }
    }

    /// <summary>
    /// Gets symbols of a specific kind.
    /// </summary>
    /// <param name="kind">The symbol kind to filter by.</param>
    /// <returns>A read-only collection of symbols of the specified kind.</returns>
    public IReadOnlyList<ISymbol> GetSymbolsByKind(CoreModels.SymbolKind kind)
    {
        return _symbolsByKind.TryGetValue(kind, out var symbols)
            ? symbols.AsReadOnly()
            : Array.Empty<ISymbol>();
    }

    /// <summary>
    /// Gets symbols with a specific accessibility.
    /// </summary>
    /// <param name="accessibility">The accessibility to filter by.</param>
    /// <returns>A read-only collection of symbols with the specified accessibility.</returns>
    public IReadOnlyList<ISymbol> GetSymbolsByAccessibility(CoreModels.Accessibility accessibility)
    {
        return _symbolsByAccessibility.TryGetValue(accessibility, out var symbols)
            ? symbols.AsReadOnly()
            : Array.Empty<ISymbol>();
    }

    /// <summary>
    /// Gets a symbol by its documentation comment ID.
    /// </summary>
    /// <param name="documentationId">The documentation comment ID to search for.</param>
    /// <returns>The symbol with the specified ID, or null if not found.</returns>
    public ISymbol? GetSymbolByDocumentationId(string documentationId)
    {
        return _symbolsByName.TryGetValue(documentationId, out var symbol) ? symbol : null;
    }

    /// <summary>
    /// Gets symbols contained within a specific type.
    /// </summary>
    /// <param name="containingType">The containing type to search for.</param>
    /// <returns>A read-only collection of symbols contained in the specified type.</returns>
    public IReadOnlyList<ISymbol> GetSymbolsByContainingType(ISymbol containingType)
    {
        return _symbolsByContainingType.TryGetValue(containingType, out var symbols)
            ? symbols.AsReadOnly()
            : Array.Empty<ISymbol>();
    }

    /// <summary>
    /// Gets symbols matching multiple criteria.
    /// </summary>
    /// <param name="kinds">The symbol kinds to include.</param>
    /// <param name="accessibilities">The accessibilities to include.</param>
    /// <returns>A collection of symbols matching all specified criteria.</returns>
    public IEnumerable<ISymbol> GetSymbolsByCriteria(
        IEnumerable<CoreModels.SymbolKind> kinds,
        IEnumerable<CoreModels.Accessibility> accessibilities)
    {
        var kindSet = kinds.ToHashSet();
        var accessibilitySet = accessibilities.ToHashSet();

        return _symbolsByAccessibility
            .Where(kvp => accessibilitySet.Contains(kvp.Key))
            .SelectMany(kvp => kvp.Value)
            .Where(symbol => kindSet.Contains(GetSymbolKind(symbol)));
    }

    /// <summary>
    /// Checks if a symbol exists in the index.
    /// </summary>
    /// <param name="symbol">The symbol to check for.</param>
    /// <returns>True if the symbol exists in the index.</returns>
    public bool ContainsSymbol(ISymbol symbol)
    {
        var documentationId = symbol?.GetDocumentationCommentId();
        return !string.IsNullOrEmpty(documentationId) && _symbolsByName.ContainsKey(documentationId);
    }

    /// <summary>
    /// Gets statistics about the symbol index.
    /// </summary>
    /// <returns>Statistics about the symbol index.</returns>
    public SymbolIndexStatistics GetStatistics()
    {
        var statistics = new SymbolIndexStatistics
        {
            TotalSymbols = TotalSymbols,
            SymbolsByKind = _symbolsByKind.ToDictionary(kvp => kvp.Key, kvp => kvp.Value.Count),
            SymbolsByAccessibility = _symbolsByAccessibility.ToDictionary(kvp => kvp.Key, kvp => kvp.Value.Count),
            NamedSymbols = _symbolsByName.Count,
            ContainingTypeMappings = _symbolsByContainingType.Count
        };

        return statistics;
    }

    /// <summary>
    /// Clears all symbols from the index.
    /// </summary>
    public void Clear()
    {
        foreach (var symbolList in _symbolsByKind.Values)
        {
            symbolList.Clear();
        }

        foreach (var symbolList in _symbolsByAccessibility.Values)
        {
            symbolList.Clear();
        }

        _symbolsByName.Clear();
        _symbolsByContainingType.Clear();
        TotalSymbols = 0;
    }

    /// <summary>
    /// Gets the symbol kind for a symbol.
    /// </summary>
    /// <param name="symbol">The symbol to get the kind for.</param>
    /// <returns>The symbol kind.</returns>
    private static CoreModels.SymbolKind GetSymbolKind(ISymbol symbol)
    {
        return symbol.Kind switch
        {
            Microsoft.CodeAnalysis.SymbolKind.NamedType => GetNamedTypeKind(symbol),
            Microsoft.CodeAnalysis.SymbolKind.Method => IsConstructor(symbol) ? CoreModels.SymbolKind.Constructor : CoreModels.SymbolKind.Method,
            Microsoft.CodeAnalysis.SymbolKind.Property => CoreModels.SymbolKind.Property,
            Microsoft.CodeAnalysis.SymbolKind.Field => CoreModels.SymbolKind.Field,
            Microsoft.CodeAnalysis.SymbolKind.Event => CoreModels.SymbolKind.Event,
            _ => CoreModels.SymbolKind.Method
        };
    }

    /// <summary>
    /// Gets the symbol kind for a named type.
    /// </summary>
    /// <param name="symbol">The named type symbol.</param>
    /// <returns>The symbol kind.</returns>
    private static CoreModels.SymbolKind GetNamedTypeKind(ISymbol symbol)
    {
        if (symbol is INamedTypeSymbol namedType)
        {
            return namedType.TypeKind switch
            {
                TypeKind.Class => CoreModels.SymbolKind.Class,
                TypeKind.Interface => CoreModels.SymbolKind.Interface,
                TypeKind.Struct => CoreModels.SymbolKind.Struct,
                TypeKind.Enum => CoreModels.SymbolKind.Enum,
                TypeKind.Delegate => CoreModels.SymbolKind.Delegate,
                _ => CoreModels.SymbolKind.Class
            };
        }

        return CoreModels.SymbolKind.Class;
    }

    /// <summary>
    /// Determines if a symbol is a constructor.
    /// </summary>
    private static bool IsConstructor(ISymbol symbol)
    {
        return symbol is IMethodSymbol method && method.MethodKind == MethodKind.Constructor;
    }
}

/// <summary>
/// Represents statistics about a symbol index.
/// </summary>
public class SymbolIndexStatistics
{
    /// <summary>
    /// Gets or sets the total number of symbols.
    /// </summary>
    public int TotalSymbols { get; set; }

    /// <summary>
    /// Gets or sets the count of symbols by kind.
    /// </summary>
    public Dictionary<CoreModels.SymbolKind, int> SymbolsByKind { get; set; } = new();

    /// <summary>
    /// Gets or sets the count of symbols by accessibility.
    /// </summary>
    public Dictionary<CoreModels.Accessibility, int> SymbolsByAccessibility { get; set; } = new();

    /// <summary>
    /// Gets or sets the number of named symbols.
    /// </summary>
    public int NamedSymbols { get; set; }

    /// <summary>
    /// Gets or sets the number of containing type mappings.
    /// </summary>
    public int ContainingTypeMappings { get; set; }
}