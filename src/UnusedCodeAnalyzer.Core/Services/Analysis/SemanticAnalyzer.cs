using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.Extensions.Logging;
using UnusedCodeAnalyzer.Core.Interfaces;
using UnusedCodeAnalyzer.Common.Logging;

namespace UnusedCodeAnalyzer.Core.Services.Analysis;

/// <summary>
/// Service for analyzing semantic models and extracting symbol information.
/// </summary>
public class SemanticAnalyzer : ISemanticAnalyzer
{
    private readonly ILogger<SemanticAnalyzer> _logger;
    private readonly Dictionary<DocumentId, SemanticModel?> _semanticModelCache = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="SemanticAnalyzer"/> class.
    /// </summary>
    /// <param name="logger">The logger.</param>
    public SemanticAnalyzer(ILogger<SemanticAnalyzer> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Gets the semantic model for a document.
    /// </summary>
    /// <param name="document">The document to get the semantic model for.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the operation and contains the semantic model.</returns>
    public async Task<SemanticModel?> GetSemanticModelAsync(
        Document document,
        CancellationToken cancellationToken = default)
    {
        if (document == null)
        {
            throw new ArgumentNullException(nameof(document));
        }

        // Check cache first
        if (_semanticModelCache.TryGetValue(document.Id, out var cachedModel))
        {
            return cachedModel;
        }

        try
        {
            _logger.LogDebug("Getting semantic model for document: {DocumentPath}", document.FilePath);

            var semanticModel = await document.GetSemanticModelAsync(cancellationToken);
            _semanticModelCache[document.Id] = semanticModel;

            if (semanticModel == null)
            {
                _logger.LogWarning("Could not get semantic model for document: {DocumentPath}", document.FilePath);
            }

            return semanticModel;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting semantic model for document: {DocumentPath}", document.FilePath);
            return null;
        }
    }

    /// <summary>
    /// Extracts all symbols from a document.
    /// </summary>
    /// <param name="document">The document to extract symbols from.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the operation and contains the collection of symbols.</returns>
    public async Task<IEnumerable<ISymbol>> ExtractSymbolsAsync(
        Document document,
        CancellationToken cancellationToken = default)
    {
        if (document == null)
        {
            throw new ArgumentNullException(nameof(document));
        }

        var semanticModel = await GetSemanticModelAsync(document, cancellationToken);
        if (semanticModel == null)
        {
            return Enumerable.Empty<ISymbol>();
        }

        var symbols = new List<ISymbol>();

        try
        {
            var root = await document.GetSyntaxRootAsync(cancellationToken);
            if (root == null)
            {
                return symbols;
            }

            _logger.LogDebug("Extracting symbols from document: {DocumentPath}", document.FilePath);

            // Extract symbols from different syntax nodes
            foreach (var node in root.DescendantNodes())
            {
                var symbol = GetSymbolForNode(node, semanticModel);
                if (symbol != null && ShouldIncludeSymbol(symbol))
                {
                    symbols.Add(symbol);
                }
            }

            // Remove duplicates and return unique symbols
            var uniqueSymbols = symbols
                .GroupBy(s => s.GetDocumentationCommentId())
                .Select(g => g.First())
                .ToList();

            _logger.LogDebug(
                "Extracted {SymbolCount} unique symbols from document: {DocumentPath}",
                uniqueSymbols.Count,
                document.FilePath);

            return uniqueSymbols;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error extracting symbols from document: {DocumentPath}", document.FilePath);
            return Enumerable.Empty<ISymbol>();
        }
    }

    /// <summary>
    /// Gets the symbol for a syntax node.
    /// </summary>
    /// <param name="node">The syntax node to get the symbol for.</param>
    /// <param name="semanticModel">The semantic model to use.</param>
    /// <returns>The symbol for the node, or null if no symbol is associated.</returns>
    public ISymbol? GetSymbolForNode(SyntaxNode node, SemanticModel semanticModel)
    {
        if (node == null || semanticModel == null)
        {
            return null;
        }

        try
        {
            return node switch
            {
                ClassDeclarationSyntax => semanticModel.GetDeclaredSymbol(node),
                InterfaceDeclarationSyntax => semanticModel.GetDeclaredSymbol(node),
                StructDeclarationSyntax => semanticModel.GetDeclaredSymbol(node),
                EnumDeclarationSyntax => semanticModel.GetDeclaredSymbol(node),
                MethodDeclarationSyntax => semanticModel.GetDeclaredSymbol(node),
                PropertyDeclarationSyntax => semanticModel.GetDeclaredSymbol(node),
                FieldDeclarationSyntax => GetFieldSymbol(node as FieldDeclarationSyntax, semanticModel).FirstOrDefault(),
                EventDeclarationSyntax => semanticModel.GetDeclaredSymbol(node),
                DelegateDeclarationSyntax => semanticModel.GetDeclaredSymbol(node),
                ConstructorDeclarationSyntax => semanticModel.GetDeclaredSymbol(node),
                DestructorDeclarationSyntax => semanticModel.GetDeclaredSymbol(node),
                _ => null
            };
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Error getting symbol for syntax node of type: {NodeType}", node.GetType().Name);
            return null;
        }
    }

    /// <summary>
    /// Gets the accessibility of a symbol.
    /// </summary>
    /// <param name="symbol">The symbol to get the accessibility for.</param>
    /// <returns>The accessibility of the symbol.</returns>
    public Core.Models.Enums.Accessibility GetAccessibility(ISymbol symbol)
    {
        if (symbol == null)
        {
            throw new ArgumentNullException(nameof(symbol));
        }

        return symbol.DeclaredAccessibility switch
        {
            Microsoft.CodeAnalysis.Accessibility.Public => Core.Models.Enums.Accessibility.Public,
            Microsoft.CodeAnalysis.Accessibility.Internal => Core.Models.Enums.Accessibility.Internal,
            Microsoft.CodeAnalysis.Accessibility.Private => Core.Models.Enums.Accessibility.Private,
            Microsoft.CodeAnalysis.Accessibility.Protected => Core.Models.Enums.Accessibility.Protected,
            Microsoft.CodeAnalysis.Accessibility.ProtectedOrInternal => Core.Models.Enums.Accessibility.ProtectedInternal,
            Microsoft.CodeAnalysis.Accessibility.ProtectedAndInternal => Core.Models.Enums.Accessibility.PrivateProtected,
            _ => Core.Models.Enums.Accessibility.Private
        };
    }

    /// <summary>
    /// Gets the symbol kind for a symbol.
    /// </summary>
    /// <param name="symbol">The symbol to get the kind for.</param>
    /// <returns>The symbol kind.</returns>
    public Core.Models.Enums.SymbolKind GetSymbolKind(ISymbol symbol)
    {
        if (symbol == null)
        {
            throw new ArgumentNullException(nameof(symbol));
        }

        return symbol.Kind switch
        {
            SymbolKind.NamedType => GetNamedTypeKind(symbol),
            SymbolKind.Method => IsConstructor(symbol) ? Core.Models.Enums.SymbolKind.Constructor : Core.Models.Enums.SymbolKind.Method,
            SymbolKind.Property => Core.Models.Enums.SymbolKind.Property,
            SymbolKind.Field => Core.Models.Enums.SymbolKind.Field,
            SymbolKind.Event => Core.Models.Enums.SymbolKind.Event,
            _ => Core.Models.Enums.SymbolKind.Method
        };
    }

    /// <summary>
    /// Clears the semantic model cache.
    /// </summary>
    public void ClearCache()
    {
        _semanticModelCache.Clear();
        _logger.LogDebug("Semantic model cache cleared");
    }

    /// <summary>
    /// Gets cache statistics.
    /// </summary>
    /// <returns>Cache statistics.</returns>
    public (int CachedDocuments, int TotalMemoryEstimate) GetCacheStatistics()
    {
        var cachedDocuments = _semanticModelCache.Count;
        var memoryEstimate = cachedDocuments * 1024; // Rough estimate of 1KB per semantic model

        return (cachedDocuments, memoryEstimate);
    }

    /// <summary>
    /// Gets field symbols from a field declaration.
    /// </summary>
    /// <param name="fieldDeclaration">The field declaration syntax.</param>
    /// <param name="semanticModel">The semantic model to use.</param>
    /// <returns>The field symbols.</returns>
    private static IEnumerable<ISymbol> GetFieldSymbol(FieldDeclarationSyntax fieldDeclaration, SemanticModel semanticModel)
    {
        foreach (var variable in fieldDeclaration.Declaration.Variables)
        {
            var symbol = semanticModel.GetDeclaredSymbol(variable);
            if (symbol != null)
            {
                yield return symbol;
            }
        }
    }

    /// <summary>
    /// Gets the symbol kind for a named type.
    /// </summary>
    /// <param name="symbol">The named type symbol.</param>
    /// <returns>The symbol kind.</returns>
    private static Core.Models.Enums.SymbolKind GetNamedTypeKind(ISymbol symbol)
    {
        if (symbol is INamedTypeSymbol namedType)
        {
            return namedType.TypeKind switch
            {
                TypeKind.Class => Core.Models.Enums.SymbolKind.Class,
                TypeKind.Interface => Core.Models.Enums.SymbolKind.Interface,
                TypeKind.Struct => Core.Models.Enums.SymbolKind.Struct,
                TypeKind.Enum => Core.Models.Enums.SymbolKind.Enum,
                TypeKind.Delegate => Core.Models.Enums.SymbolKind.Delegate,
                _ => Core.Models.Enums.SymbolKind.Class
            };
        }

        return Core.Models.Enums.SymbolKind.Class;
    }

    /// <summary>
    /// Determines if a symbol is a constructor.
    /// </summary>
    /// <param name="symbol">The symbol to check.</param>
    /// <returns>True if the symbol is a constructor.</returns>
    private static bool IsConstructor(ISymbol symbol)
    {
        return symbol is IMethodSymbol method && method.MethodKind == MethodKind.Constructor;
    }

    /// <summary>
    /// Determines if a symbol should be included in analysis.
    /// </summary>
    /// <param name="symbol">The symbol to check.</param>
    /// <returns>True if the symbol should be included.</returns>
    private static bool ShouldIncludeSymbol(ISymbol symbol)
    {
        if (symbol == null)
        {
            return false;
        }

        // Skip compiler-generated symbols
        if (symbol.IsImplicitlyDeclared)
        {
            return false;
        }

        // Skip symbols from generated files
        if (symbol.Locations.Any(loc => loc.IsInSource && loc.GetLineSpan().Path.EndsWith(".g.cs", StringComparison.OrdinalIgnoreCase)))
        {
            return false;
        }

        return true;
    }
}

/// <summary>
/// Interface for semantic analysis operations.
/// </summary>
public interface ISemanticAnalyzer
{
    /// <summary>
    /// Gets the semantic model for a document.
    /// </summary>
    /// <param name="document">The document to get the semantic model for.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the operation and contains the semantic model.</returns>
    Task<SemanticModel?> GetSemanticModelAsync(Document document, CancellationToken cancellationToken = default);

    /// <summary>
    /// Extracts all symbols from a document.
    /// </summary>
    /// <param name="document">The document to extract symbols from.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the operation and contains the collection of symbols.</returns>
    Task<IEnumerable<ISymbol>> ExtractSymbolsAsync(Document document, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the symbol for a syntax node.
    /// </summary>
    /// <param name="node">The syntax node to get the symbol for.</param>
    /// <param name="semanticModel">The semantic model to use.</param>
    /// <returns>The symbol for the node, or null if no symbol is associated.</returns>
    ISymbol? GetSymbolForNode(SyntaxNode node, SemanticModel semanticModel);

    /// <summary>
    /// Gets the accessibility of a symbol.
    /// </summary>
    /// <param name="symbol">The symbol to get the accessibility for.</param>
    /// <returns>The accessibility of the symbol.</returns>
    Core.Models.Enums.Accessibility GetAccessibility(ISymbol symbol);

    /// <summary>
    /// Gets the symbol kind for a symbol.
    /// </summary>
    /// <param name="symbol">The symbol to get the kind for.</param>
    /// <returns>The symbol kind.</returns>
    Core.Models.Enums.SymbolKind GetSymbolKind(ISymbol symbol);

    /// <summary>
    /// Clears the semantic model cache.
    /// </summary>
    void ClearCache();

    /// <summary>
    /// Gets cache statistics.
    /// </summary>
    /// <returns>Cache statistics.</returns>
    (int CachedDocuments, int TotalMemoryEstimate) GetCacheStatistics();
}