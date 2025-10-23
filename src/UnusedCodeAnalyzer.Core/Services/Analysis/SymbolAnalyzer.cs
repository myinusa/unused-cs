using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.FindSymbols;
using Microsoft.Extensions.Logging;
using UnusedCodeAnalyzer.Core.Interfaces;
using UnusedCodeAnalyzer.Core.Models.Analysis;
using UnusedCodeAnalyzer.Core.Models.Configuration;
using UnusedCodeAnalyzer.Core.Models.Enums;

// Alias directive to resolve ambiguity
using CustomReferenceLocation = UnusedCodeAnalyzer.Core.Models.Analysis.ReferenceLocation;

namespace UnusedCodeAnalyzer.Core.Services.Analysis;

/// <summary>
/// Service for analyzing individual symbols for usage and reference patterns.
/// </summary>
public class SymbolAnalyzer : ISymbolAnalyzer
{
    private readonly ILogger<SymbolAnalyzer> _logger;
    private readonly ISymbolDiscoveryService _symbolDiscoveryService;
    private readonly IDynamicAccessDetector _dynamicAccessDetector;
    private readonly ISemanticAnalyzer _semanticAnalyzer;

    /// <summary>
    /// Initializes a new instance of the <see cref="SymbolAnalyzer"/> class.
    /// </summary>
    /// <param name="logger">The logger.</param>
    /// <param name="symbolDiscoveryService">The symbol discovery service.</param>
    /// <param name="dynamicAccessDetector">The dynamic access detector.</param>
    /// <param name="semanticAnalyzer">The semantic analyzer.</param>
    public SymbolAnalyzer(
        ILogger<SymbolAnalyzer> logger,
        ISymbolDiscoveryService symbolDiscoveryService,
        IDynamicAccessDetector dynamicAccessDetector,
        ISemanticAnalyzer semanticAnalyzer)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _symbolDiscoveryService = symbolDiscoveryService ?? throw new ArgumentNullException(nameof(symbolDiscoveryService));
        _dynamicAccessDetector = dynamicAccessDetector ?? throw new ArgumentNullException(nameof(dynamicAccessDetector));
        _semanticAnalyzer = semanticAnalyzer ?? throw new ArgumentNullException(nameof(semanticAnalyzer));
    }

    /// <summary>
    /// Determines if a symbol is unused within the solution.
    /// </summary>
    /// <param name="symbol">The symbol to analyze.</param>
    /// <param name="compilation">Compilation context.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Symbol usage analysis result.</returns>
    public async Task<SymbolUsageResult> AnalyzeSymbolUsageAsync(
        ISymbol symbol,
        Compilation compilation,
        CancellationToken cancellationToken = default)
    {
        if (symbol == null)
        {
            throw new ArgumentNullException(nameof(symbol));
        }

        if (compilation == null)
        {
            throw new ArgumentNullException(nameof(compilation));
        }

        try
        {
            _logger.LogDebug("Analyzing symbol usage: {SymbolName}", symbol.Name);

            var result = new SymbolUsageResult
            {
                IsUsed = false,
                Reason = SymbolReason.NoReferences,
                Confidence = ConfidenceLevel.High
            };

            // Check if symbol is dynamically accessed
            var isDynamicallyAccessed = await IsDynamicallyAccessedAsync(symbol, compilation);
            result.IsDynamicallyAccessed = isDynamicallyAccessed;

            // Find all references to the symbol
            var references = new List<CustomReferenceLocation>();
            await foreach (var reference in FindReferencesAsync(symbol, compilation.Solution, cancellationToken))
            {
                references.Add(reference);
            }

            result.References = references;

            // Determine if symbol is used based on references and dynamic access
            result.IsUsed = references.Any() || isDynamicallyAccessed;

            // Calculate confidence level
            result.Confidence = CalculateConfidenceLevel(symbol, references, isDynamicallyAccessed);

            // Determine the reason for usage status
            result.Reason = DetermineSymbolReason(symbol, references, isDynamicallyAccessed);

            // Add analysis notes
            AddAnalysisNotes(result, symbol, references, isDynamicallyAccessed);

            // Add metadata
            result.AddMetadata("SymbolKind", _semanticAnalyzer.GetSymbolKind(symbol));
            result.AddMetadata("Accessibility", _semanticAnalyzer.GetAccessibility(symbol));
            result.AddMetadata("ReferenceCount", references.Count);
            result.AddMetadata("IsCompilerGenerated", symbol.IsImplicitlyDeclared);
            result.AddMetadata("IsDefinition", symbol.Locations.Any(loc => loc.IsInSource));

            _logger.LogDebug(
                "Symbol analysis completed for {SymbolName}: IsUsed={IsUsed}, Confidence={Confidence}, Reason={Reason}",
                symbol.Name,
                result.IsUsed,
                result.Confidence,
                result.Reason);

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error analyzing symbol usage for: {SymbolName}", symbol.Name);
            throw;
        }
    }

    /// <summary>
    /// Finds all references to a symbol across the solution.
    /// </summary>
    /// <param name="symbol">The symbol to find references for.</param>
    /// <param name="solution">Solution context.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>All reference locations for the symbol.</returns>
    public async IAsyncEnumerable<CustomReferenceLocation> FindReferencesAsync(
        ISymbol symbol,
        Solution solution,
        CancellationToken cancellationToken = default)
    {
        if (symbol == null)
        {
            throw new ArgumentNullException(nameof(symbol));
        }

        if (solution == null)
        {
            throw new ArgumentNullException(nameof(solution));
        }

        try
        {
            _logger.LogDebug("Finding references for symbol: {SymbolName}", symbol.Name);

            // Use Roslyn's FindSymbols API to find references
            var symbolReferences = await SymbolFinder.FindReferencesAsync(symbol, solution, cancellationToken);

            foreach (var referencedSymbol in symbolReferences)
            {
                foreach (var location in referencedSymbol.Locations)
                {
                    if (location.IsInSource)
                    {
                        var referenceLocation = await CreateReferenceLocationAsync(
                            location,
                            referencedSymbol.Definition,
                            solution,
                            cancellationToken);

                        if (referenceLocation != null)
                        {
                            yield return referenceLocation;
                        }
                    }
                }
            }

            _logger.LogDebug("Found {ReferenceCount} references for symbol: {SymbolName}",
                symbolReferences.Sum(rs => rs.Locations.Count), symbol.Name);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error finding references for symbol: {SymbolName}", symbol.Name);
        }
    }

    /// <summary>
    /// Determines if a symbol is accessed through reflection or other dynamic means.
    /// </summary>
    /// <param name="symbol">The symbol to check.</param>
    /// <param name="compilation">Compilation context.</param>
    /// <returns>True if symbol is dynamically accessed.</returns>
    public async Task<bool> IsDynamicallyAccessedAsync(ISymbol symbol, Compilation compilation)
    {
        if (symbol == null)
        {
            throw new ArgumentNullException(nameof(symbol));
        }

        if (compilation == null)
        {
            throw new ArgumentNullException(nameof(compilation));
        }

        try
        {
            _logger.LogDebug("Checking dynamic access for symbol: {SymbolName}", symbol.Name);

            // Check for reflection usage
            var reflectionInfo = await _dynamicAccessDetector.DetectReflectionUsageAsync(symbol, compilation);
            if (reflectionInfo?.HasAnyReflectionUsage == true)
            {
                _logger.LogDebug("Symbol {SymbolName} has reflection usage", symbol.Name);
                return true;
            }

            // Check for dependency injection usage
            var diInfo = await _dynamicAccessDetector.DetectDependencyInjectionUsageAsync(symbol, compilation);
            if (diInfo?.HasAnyDIUsage == true)
            {
                _logger.LogDebug("Symbol {SymbolName} has dependency injection usage", symbol.Name);
                return true;
            }

            // Check for serialization usage
            var serializationInfo = await _dynamicAccessDetector.DetectSerializationUsageAsync(symbol, compilation);
            if (serializationInfo?.HasAnySerializationUsage == true)
            {
                _logger.LogDebug("Symbol {SymbolName} has serialization usage", symbol.Name);
                return true;
            }

            return false;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error checking dynamic access for symbol: {SymbolName}", symbol.Name);
            return false;
        }
    }

    /// <summary>
    /// Determines if a symbol should be analyzed based on configuration and criteria.
    /// </summary>
    /// <param name="symbol">The symbol to check.</param>
    /// <param name="configuration">The analysis configuration.</param>
    /// <returns>True if the symbol should be analyzed, false otherwise.</returns>
    public bool ShouldAnalyzeSymbol(ISymbol symbol, AnalysisConfiguration configuration)
    {
        if (symbol == null)
        {
            return false;
        }

        if (configuration?.Options == null)
        {
            return false;
        }

        try
        {
            // Use symbol discovery service criteria
            var shouldAnalyze = _symbolDiscoveryService.ShouldAnalyzeSymbol(
                symbol,
                configuration.Options.MinimumAccessibility,
                configuration.Options.IncludeConstructors);

            // Additional criteria specific to symbol analysis
            if (shouldAnalyze)
            {
                // Skip symbols with special attributes
                var skipAttributes = new[] { "Obsolete", "Experimental", "DebuggerStepThrough" };
                shouldAnalyze = !symbol.GetAttributes()
                    .Any(attr => skipAttributes.Contains(attr.AttributeClass?.Name));

                // Skip symbols from external libraries (if configured)
                if (configuration.Options.ExternalReferencesOnly)
                {
                    shouldAnalyze = symbol.Locations.Any(loc => loc.IsInSource);
                }
            }

            _logger.LogDebug("Symbol {SymbolName} should be analyzed: {ShouldAnalyze}",
                symbol.Name, shouldAnalyze);

            return shouldAnalyze;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error determining if symbol should be analyzed: {SymbolName}", symbol.Name);
            return false;
        }
    }

    /// <summary>
    /// Gets the location where a symbol is defined.
    /// </summary>
    /// <param name="symbol">The symbol to get the location for.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the operation and contains the symbol location information.</returns>
    public async Task<(string FilePath, int LineNumber, int ColumnNumber)> GetSymbolLocationAsync(
        ISymbol symbol,
        CancellationToken cancellationToken = default)
    {
        if (symbol == null)
        {
            throw new ArgumentNullException(nameof(symbol));
        }

        try
        {
            var locations = symbol.Locations.Where(loc => loc.IsInSource).ToList();

            if (!locations.Any())
            {
                return (string.Empty, 0, 0);
            }

            var location = locations.First();
            var lineSpan = location.GetLineSpan();

            return (
                lineSpan.Path ?? string.Empty,
                lineSpan.StartLinePosition.Line + 1, // Convert to 1-based
                lineSpan.StartLinePosition.Character + 1 // Convert to 1-based
            );
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error getting symbol location for: {SymbolName}", symbol.Name);
            return (string.Empty, 0, 0);
        }
    }

    /// <summary>
    /// Calculates the confidence level for symbol usage analysis.
    /// </summary>
    /// <param name="symbol">The symbol to analyze.</param>
    /// <param name="references">The found references.</param>
    /// <param name="isDynamicallyAccessed">Whether the symbol is dynamically accessed.</param>
    /// <returns>The confidence level.</returns>
    public ConfidenceLevel CalculateConfidenceLevel(
        ISymbol symbol,
        IEnumerable<CustomReferenceLocation> references,
        bool isDynamicallyAccessed)
    {
        try
        {
            var referenceList = references.ToList();
            var hasReferences = referenceList.Any();
            var isCompilerGenerated = symbol.IsImplicitlyDeclared;
            var accessibility = _semanticAnalyzer.GetAccessibility(symbol);
            var symbolKind = _semanticAnalyzer.GetSymbolKind(symbol);

            // High confidence scenarios
            if (hasReferences && !isDynamicallyAccessed && !isCompilerGenerated)
            {
                return ConfidenceLevel.High;
            }

            // Medium confidence scenarios
            if (isDynamicallyAccessed || isCompilerGenerated)
            {
                return ConfidenceLevel.Medium;
            }

            // Low confidence scenarios
            if (!hasReferences && accessibility == Core.Models.Enums.Accessibility.Public)
            {
                // Public symbols with no references might be used externally
                return ConfidenceLevel.Low;
            }

            // Special cases for certain symbol types
            if (symbolKind == SymbolKind.Event || symbolKind == SymbolKind.Delegate)
            {
                // Events and delegates are often used through reflection
                return ConfidenceLevel.Medium;
            }

            return hasReferences ? ConfidenceLevel.High : ConfidenceLevel.Medium;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error calculating confidence level for symbol: {SymbolName}", symbol.Name);
            return ConfidenceLevel.Low;
        }
    }

    /// <summary>
    /// Determines the reason why a symbol is considered unused or used.
    /// </summary>
    /// <param name="symbol">The symbol to analyze.</param>
    /// <param name="references">The found references to the symbol.</param>
    /// <param name="isDynamicallyAccessed">Whether the symbol is dynamically accessed.</param>
    /// <returns>The symbol reason.</returns>
    public SymbolReason DetermineSymbolReason(
        ISymbol symbol,
        IEnumerable<CustomReferenceLocation> references,
        bool isDynamicallyAccessed)
    {
        try
        {
            var referenceList = references.ToList();

            if (isDynamicallyAccessed)
            {
                // Check what type of dynamic access
                var hasTestReferences = referenceList.Any(r => r.IsTestCode);
                var hasGeneratedReferences = referenceList.Any(r => r.IsGeneratedCode);

                if (hasTestReferences && !hasGeneratedReferences)
                {
                    return SymbolReason.OnlyInTests;
                }

                return SymbolReason.OnlyReflectionUsage;
            }

            if (!referenceList.Any())
            {
                return SymbolReason.NoReferences;
            }

            // Check if all references are in generated code
            if (referenceList.All(r => r.IsGeneratedCode))
            {
                return SymbolReason.GeneratedCode;
            }

            // Default to no references if we can't determine a specific reason
            return SymbolReason.NoReferences;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error determining symbol reason for: {SymbolName}", symbol.Name);
            return SymbolReason.NoReferences;
        }
    }

    /// <summary>
    /// Creates a reference location from a Roslyn location.
    /// </summary>
    /// <param name="location">The Roslyn location.</param>
    /// <param name="symbol">The referenced symbol.</param>
    /// <param name="solution">The solution context.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The reference location.</returns>
    private async Task<Models.Analysis.ReferenceLocation?> CreateReferenceLocationAsync(
        Location location,
        ISymbol symbol,
        Solution solution,
        CancellationToken cancellationToken)
    {
        try
        {
            var lineSpan = location.GetLineSpan();
            var filePath = lineSpan.Path;
            var document = solution.GetDocument(filePath);

            if (document == null)
            {
                return null;
            }

            var syntaxTree = await document.GetSyntaxTreeAsync(cancellationToken);
            if (syntaxTree == null)
            {
                return null;
            }

            var root = await syntaxTree.GetRootAsync(cancellationToken);
            var syntaxNode = root.FindNode(location.SourceSpan);

            var semanticModel = await document.GetSemanticModelAsync(cancellationToken);
            var symbolInfo = semanticModel?.GetSymbolInfo(syntaxNode);

            var referenceLocation = new Models.Analysis.ReferenceLocation
            {
                FilePath = filePath,
                LineNumber = lineSpan.StartLinePosition.Line + 1,
                ColumnNumber = lineSpan.StartLinePosition.Character + 1,
                Text = syntaxNode.ToString(),
                ProjectName = document.Project.Name,
                Context = GetContext(syntaxNode, root),
                IsDefinition = symbol.Equals(symbolInfo?.Symbol),
                IsGeneratedCode = IsGeneratedCode(filePath),
                IsTestCode = IsTestCode(document.Project.Name)
            };

            // Determine reference type
            referenceLocation.ReferenceType = DetermineReferenceType(syntaxNode, semanticModel);

            return referenceLocation;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error creating reference location");
            return null;
        }
    }

    /// <summary>
    /// Gets the context around a syntax node.
    /// </summary>
    /// <param name="node">The syntax node.</param>
    /// <param name="root">The syntax root.</param>
    /// <returns>The context text.</returns>
    private static string GetContext(Microsoft.CodeAnalysis.SyntaxNode node, Microsoft.CodeAnalysis.SyntaxNode root)
    {
        try
        {
            var text = root.GetText();
            var fullText = text.ToString();
            var start = Math.Max(0, node.SpanStart - 50);
            var length = Math.Min(node.Span.Length + 100, fullText.Length - start);
            return fullText.Substring(start, length);
        }
        catch
        {
            return string.Empty;
        }
    }

    /// <summary>
    /// Determines if a file is generated code.
    /// </summary>
    /// <param name="filePath">The file path.</param>
    /// <returns>True if the file is generated code.</returns>
    private static bool IsGeneratedCode(string filePath)
    {
        return filePath.EndsWith(".g.cs", StringComparison.OrdinalIgnoreCase) ||
               filePath.EndsWith(".generated.cs", StringComparison.OrdinalIgnoreCase) ||
               filePath.Contains("Generated", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Determines if a project is a test project.
    /// </summary>
    /// <param name="projectName">The project name.</param>
    /// <returns>True if the project is a test project.</returns>
    private static bool IsTestCode(string projectName)
    {
        return projectName.Contains("Test", StringComparison.OrdinalIgnoreCase) ||
               projectName.Contains("Tests", StringComparison.OrdinalIgnoreCase) ||
               projectName.EndsWith(".Tests", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Determines the type of reference.
    /// </summary>
    /// <param name="node">The syntax node.</param>
    /// <param name="semanticModel">The semantic model.</param>
    /// <returns>The reference type.</returns>
    private static ReferenceType DetermineReferenceType(
        Microsoft.CodeAnalysis.SyntaxNode node,
        Microsoft.CodeAnalysis.SemanticModel? semanticModel)
    {
        try
        {
            // Check for reflection patterns
            var nodeText = node.ToString();
            if (nodeText.Contains("GetType") || nodeText.Contains("GetMethod") ||
                nodeText.Contains("Activator") || nodeText.Contains("Invoke"))
            {
                return ReferenceType.Reflection;
            }

            // Check for dependency injection patterns
            if (nodeText.Contains("Inject") || nodeText.Contains("FromServices") ||
                nodeText.Contains("ServiceProvider"))
            {
                return ReferenceType.DependencyInjection;
            }

            // Check for serialization patterns
            if (nodeText.Contains("Serializable") || nodeText.Contains("JsonProperty") ||
                nodeText.Contains("DataContract"))
            {
                return ReferenceType.Serialization;
            }

            return ReferenceType.Direct;
        }
        catch
        {
            return ReferenceType.Unknown;
        }
    }

    /// <summary>
    /// Adds analysis notes to the result.
    /// </summary>
    /// <param name="result">The result to add notes to.</param>
    /// <param name="symbol">The analyzed symbol.</param>
    /// <param name="references">The found references.</param>
    /// <param name="isDynamicallyAccessed">Whether the symbol is dynamically accessed.</param>
    private void AddAnalysisNotes(
        SymbolUsageResult result,
        ISymbol symbol,
        List<CustomReferenceLocation> references,
        bool isDynamicallyAccessed)
    {
        if (symbol.IsImplicitlyDeclared)
        {
            result.AddNote("Symbol is compiler-generated");
        }

        if (isDynamicallyAccessed)
        {
            result.AddNote("Symbol is accessed through dynamic means (reflection, DI, or serialization)");
        }

        if (references.Any(r => r.IsTestCode))
        {
            result.AddNote("Symbol has references in test code");
        }

        if (references.Any(r => r.IsGeneratedCode))
        {
            result.AddNote("Symbol has references in generated code");
        }

        if (_semanticAnalyzer.GetAccessibility(symbol) == Core.Models.Enums.Accessibility.Public && !references.Any())
        {
            result.AddNote("Public symbol with no references found - may be used externally");
        }
    }
}