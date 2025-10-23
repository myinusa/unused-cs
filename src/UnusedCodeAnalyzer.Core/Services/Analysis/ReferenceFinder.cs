using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.FindSymbols;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.Extensions.Logging;
using System.Collections.Concurrent;
using UnusedCodeAnalyzer.Core.Interfaces;
using UnusedCodeAnalyzer.Core.Models.Analysis;
using UnusedCodeAnalyzer.Core.Models.Configuration;
using UnusedCodeAnalyzer.Core.Models.Enums;
using UnusedCodeAnalyzer.Common.Logging;

// Alias directives to resolve ambiguity
using CustomReferenceLocation = UnusedCodeAnalyzer.Core.Models.Analysis.ReferenceLocation;
using CustomSymbolKind = UnusedCodeAnalyzer.Core.Models.Enums.SymbolKind;

namespace UnusedCodeAnalyzer.Core.Services.Analysis;

/// <summary>
/// Comprehensive service for discovering and analyzing symbol references across solutions.
/// Extends the basic reference finding capabilities from SymbolAnalyzer with advanced patterns
/// and optimizations for large solutions.
/// </summary>
public class ReferenceFinder : IReferenceFinder
{
    private readonly ILogger<ReferenceFinder> _logger;
    private readonly ISymbolDiscoveryService _symbolDiscoveryService;
    private readonly IDynamicAccessDetector _dynamicAccessDetector;
    private readonly ISemanticAnalyzer _semanticAnalyzer;
    private readonly ConcurrentDictionary<string, List<CustomReferenceLocation>> _referenceCache;
    private readonly SemaphoreSlim _processingSemaphore;

    /// <summary>
    /// Initializes a new instance of the <see cref="ReferenceFinder"/> class.
    /// </summary>
    /// <param name="logger">The logger.</param>
    /// <param name="symbolDiscoveryService">The symbol discovery service.</param>
    /// <param name="dynamicAccessDetector">The dynamic access detector.</param>
    /// <param name="semanticAnalyzer">The semantic analyzer.</param>
    public ReferenceFinder(
        ILogger<ReferenceFinder> logger,
        ISymbolDiscoveryService symbolDiscoveryService,
        IDynamicAccessDetector dynamicAccessDetector,
        ISemanticAnalyzer semanticAnalyzer)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _symbolDiscoveryService = symbolDiscoveryService ?? throw new ArgumentNullException(nameof(symbolDiscoveryService));
        _dynamicAccessDetector = dynamicAccessDetector ?? throw new ArgumentNullException(nameof(dynamicAccessDetector));
        _semanticAnalyzer = semanticAnalyzer ?? throw new ArgumentNullException(nameof(semanticAnalyzer));

        _referenceCache = new ConcurrentDictionary<string, List<CustomReferenceLocation>>();
        _processingSemaphore = new SemaphoreSlim(Environment.ProcessorCount, Environment.ProcessorCount);
    }

    /// <summary>
    /// Finds all references to a symbol across the entire solution with comprehensive analysis.
    /// </summary>
    /// <param name="symbol">The symbol to find references for.</param>
    /// <param name="solution">The solution context.</param>
    /// <param name="options">Reference finding options.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Comprehensive reference analysis result.</returns>
    public async Task<ReferenceAnalysisResult> FindReferencesComprehensiveAsync(
        ISymbol symbol,
        Solution solution,
        ReferenceFinderOptions? options = null,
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

        options ??= new ReferenceFinderOptions();

        try
        {
            _logger.LogDebug("Starting comprehensive reference analysis for symbol: {SymbolName}", symbol.Name);

            var result = new ReferenceAnalysisResult
            {
                SymbolName = symbol.Name,
                FullyQualifiedName = symbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
                SymbolKind = _semanticAnalyzer.GetSymbolKind(symbol),
                AnalysisStartTime = DateTime.UtcNow
            };

            // Check cache first
            var cacheKey = GenerateCacheKey(symbol, solution);
            if (_referenceCache.TryGetValue(cacheKey, out var cachedReferences))
            {
                result.DirectReferences = cachedReferences;
                result.HasCachedResults = true;
                _logger.LogDebug("Using cached references for symbol: {SymbolName}", symbol.Name);
            }
            else
            {
                // Find direct references using SymbolFinder
                result.DirectReferences = await FindDirectReferencesAsync(symbol, solution, options, cancellationToken);

                // Cache the results
                _referenceCache.TryAdd(cacheKey, result.DirectReferences);
            }

            // Find indirect references
            if (options.IncludeIndirectReferences)
            {
                result.IndirectReferences = await FindIndirectReferencesAsync(symbol, solution, result.DirectReferences, options, cancellationToken);
            }

            // Find dynamic references
            if (options.IncludeDynamicReferences)
            {
                result.DynamicReferences = await FindDynamicReferencesAsync(symbol, solution, options, cancellationToken);
            }

            // Find reflection references
            if (options.IncludeReflectionReferences)
            {
                result.ReflectionReferences = await FindReflectionReferencesAsync(symbol, solution, options, cancellationToken);
            }

            // Categorize and analyze references
            result.CategorizedReferences = CategorizeReferences(result.GetAllReferences(), options);
            result.Statistics = CalculateReferenceStatistics(result);

            // Apply filters
            if (options.Filters?.Any() == true)
            {
                result.FilteredReferences = ApplyReferenceFilters(result.GetAllReferences(), options.Filters);
            }
            else
            {
                result.FilteredReferences = result.GetAllReferences();
            }

            // Calculate confidence levels
            result.ConfidenceLevel = CalculateOverallReferenceConfidence(symbol, result, options);

            result.AnalysisEndTime = DateTime.UtcNow;
            result.TotalReferenceCount = result.FilteredReferences.Count;

            _logger.LogDebug(
                "Comprehensive reference analysis completed for {SymbolName}: {TotalReferences} references found in {Duration}ms",
                symbol.Name,
                result.TotalReferenceCount,
                (result.AnalysisEndTime - result.AnalysisStartTime).TotalMilliseconds);

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during comprehensive reference analysis for symbol: {SymbolName}", symbol.Name);
            throw;
        }
    }

    /// <summary>
    /// Finds references in a specific project with optimized processing.
    /// </summary>
    /// <param name="symbol">The symbol to find references for.</param>
    /// <param name="project">The project to search in.</param>
    /// <param name="options">Reference finding options.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>References found in the specified project.</returns>
    public async Task<IEnumerable<CustomReferenceLocation>> FindReferencesInProjectAsync(
        ISymbol symbol,
        Project project,
        ReferenceFinderOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        if (symbol == null)
        {
            throw new ArgumentNullException(nameof(symbol));
        }

        if (project == null)
        {
            throw new ArgumentNullException(nameof(project));
        }

        options ??= new ReferenceFinderOptions();

        try
        {
            _logger.LogDebug("Finding references for symbol {SymbolName} in project {ProjectName}",
                symbol.Name, project.Name);

            var projectReferences = new List<CustomReferenceLocation>();

            // Use SymbolFinder for efficient reference discovery in the project
            var symbolReferences = await SymbolFinder.FindReferencesAsync(symbol, project, cancellationToken);

            foreach (var referencedSymbol in symbolReferences)
            {
                foreach (var location in referencedSymbol.Locations)
                {
                    if (location.IsInSource && ShouldIncludeLocation(location, options))
                    {
                        var referenceLocation = await CreateReferenceLocationAsync(
                            location,
                            referencedSymbol.Definition,
                            project.Solution,
                            cancellationToken);

                        if (referenceLocation != null)
                        {
                            projectReferences.Add(referenceLocation);
                        }
                    }
                }
            }

            // Handle special cases for project-specific analysis
            await HandleProjectSpecificReferencesAsync(symbol, project, projectReferences, options, cancellationToken);

            _logger.LogDebug("Found {ReferenceCount} references for symbol {SymbolName} in project {ProjectName}",
                projectReferences.Count, symbol.Name, project.Name);

            return projectReferences;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error finding references for symbol {SymbolName} in project {ProjectName}",
                symbol.Name, project.Name);
            return Enumerable.Empty<CustomReferenceLocation>();
        }
    }

    /// <summary>
    /// Finds cross-project references with dependency analysis.
    /// </summary>
    /// <param name="symbol">The symbol to find references for.</param>
    /// <param name="solution">The solution context.</param>
    /// <param name="options">Reference finding options.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Cross-project references with dependency information.</returns>
    public async Task<CrossProjectReferenceResult> FindCrossProjectReferencesAsync(
        ISymbol symbol,
        Solution solution,
        ReferenceFinderOptions? options = null,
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

        options ??= new ReferenceFinderOptions();

        try
        {
            _logger.LogDebug("Analyzing cross-project references for symbol: {SymbolName}", symbol.Name);

            var result = new CrossProjectReferenceResult
            {
                SymbolName = symbol.Name,
                AnalyzedProjects = new List<string>(),
                ProjectReferences = new Dictionary<string, List<CustomReferenceLocation>>(),
                DependencyChain = new List<string>()
            };

            var symbolProjects = GetProjectsContainingSymbol(symbol, solution);
            var allProjects = solution.Projects.ToList();

            // Find references in each project
            var tasks = allProjects.Select(async project =>
            {
                await _processingSemaphore.WaitAsync(cancellationToken);
                try
                {
                    var references = await FindReferencesInProjectAsync(symbol, project, options, cancellationToken);
                    if (references.Any())
                    {
                        lock (result.ProjectReferences)
                        {
                            result.ProjectReferences[project.Name] = references.ToList();
                            result.AnalyzedProjects.Add(project.Name);
                        }
                    }
                }
                finally
                {
                    _processingSemaphore.Release();
                }
            });

            await Task.WhenAll(tasks);

            // Analyze dependency chain
            result.DependencyChain = AnalyzeDependencyChain(symbolProjects, result.ProjectReferences.Keys.ToList(), solution);

            _logger.LogDebug("Cross-project analysis completed for {SymbolName}: {ProjectCount} projects with references",
                symbol.Name, result.ProjectReferences.Count);

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during cross-project reference analysis for symbol: {SymbolName}", symbol.Name);
            throw;
        }
    }

    /// <summary>
    /// Optimized batch reference finding for multiple symbols.
    /// </summary>
    /// <param name="symbols">The symbols to find references for.</param>
    /// <param name="solution">The solution context.</param>
    /// <param name="options">Reference finding options.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Batch reference analysis results.</returns>
    public async Task<BatchReferenceResult> FindReferencesBatchAsync(
        IEnumerable<ISymbol> symbols,
        Solution solution,
        ReferenceFinderOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        if (symbols == null)
        {
            throw new ArgumentNullException(nameof(symbols));
        }

        if (solution == null)
        {
            throw new ArgumentNullException(nameof(solution));
        }

        options ??= new ReferenceFinderOptions();

        var symbolList = symbols.ToList();
        var result = new BatchReferenceResult
        {
            TotalSymbols = symbolList.Count,
            ProcessedSymbols = 0,
            Results = new Dictionary<string, ReferenceAnalysisResult>(),
            StartTime = DateTime.UtcNow
        };

        _logger.LogDebug("Starting batch reference analysis for {SymbolCount} symbols", symbolList.Count);

        try
        {
            // Process symbols in batches to optimize performance
            const int batchSize = 10;
            var batches = symbolList.Chunk(batchSize);

            foreach (var batch in batches)
            {
                var batchTasks = batch.Select(async symbol =>
                {
                    try
                    {
                        var analysisResult = await FindReferencesComprehensiveAsync(symbol, solution, options, cancellationToken);

                        lock (result.Results)
                        {
                            result.Results[symbol.GetDocumentationCommentId() ?? symbol.Name] = analysisResult;
                            result.ProcessedSymbols++;
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Error analyzing symbol {SymbolName} in batch", symbol.Name);

                        lock (result.Errors)
                        {
                            result.Errors.Add($"Error analyzing {symbol.Name}: {ex.Message}");
                        }
                    }
                });

                await Task.WhenAll(batchTasks);

                // Check cancellation
                cancellationToken.ThrowIfCancellationRequested();

                // Report progress
                _logger.LogDebug("Batch progress: {Processed}/{Total} symbols processed",
                    result.ProcessedSymbols, result.TotalSymbols);
            }

            result.EndTime = DateTime.UtcNow;
            result.Duration = result.EndTime - result.StartTime;
            result.Success = result.Errors.Count == 0;

            _logger.LogDebug(
                "Batch reference analysis completed: {Processed}/{Total} symbols in {Duration}ms with {ErrorCount} errors",
                result.ProcessedSymbols,
                result.TotalSymbols,
                result.Duration.TotalMilliseconds,
                result.Errors.Count);

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during batch reference analysis");
            result.Success = false;
            result.Errors.Add($"Batch analysis failed: {ex.Message}");
            return result;
        }
    }

    /// <summary>
    /// Clears the reference cache.
    /// </summary>
    public void ClearCache()
    {
        _referenceCache.Clear();
        _logger.LogDebug("Reference cache cleared");
    }

    /// <summary>
    /// Gets cache statistics.
    /// </summary>
    /// <returns>Cache statistics.</returns>
    public CacheStatistics GetCacheStatistics()
    {
        return new CacheStatistics
        {
            CachedSymbolCount = _referenceCache.Count,
            TotalCachedReferences = _referenceCache.Values.Sum(list => list.Count),
            MemoryUsageEstimate = EstimateCacheMemoryUsage()
        };
    }

    #region Private Helper Methods

    /// <summary>
    /// Finds direct references using SymbolFinder API.
    /// </summary>
    private async Task<List<CustomReferenceLocation>> FindDirectReferencesAsync(
        ISymbol symbol,
        Solution solution,
        ReferenceFinderOptions options,
        CancellationToken cancellationToken)
    {
        var references = new List<CustomReferenceLocation>();

        try
        {
            var symbolReferences = await SymbolFinder.FindReferencesAsync(symbol, solution, cancellationToken);

            foreach (var referencedSymbol in symbolReferences)
            {
                foreach (var location in referencedSymbol.Locations)
                {
                    if (location.IsInSource && ShouldIncludeLocation(location, options))
                    {
                        var referenceLocation = await CreateReferenceLocationAsync(
                            location,
                            referencedSymbol.Definition,
                            solution,
                            cancellationToken);

                        if (referenceLocation != null)
                        {
                            references.Add(referenceLocation);
                        }
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error finding direct references for symbol: {SymbolName}", symbol.Name);
        }

        return references;
    }

    /// <summary>
    /// Finds indirect references through inheritance and interface implementation.
    /// </summary>
    private async Task<List<CustomReferenceLocation>> FindIndirectReferencesAsync(
        ISymbol symbol,
        Solution solution,
        List<CustomReferenceLocation> directReferences,
        ReferenceFinderOptions options,
        CancellationToken cancellationToken)
    {
        var indirectReferences = new List<CustomReferenceLocation>();

        try
        {
            // Find references to derived types that might use this symbol
            if (symbol is INamedTypeSymbol namedType)
            {
                var derivedTypes = await SymbolFinder.FindDerivedTypesAsync(namedType, solution, cancellationToken);

                foreach (var derivedType in derivedTypes)
                {
                    var derivedReferences = await FindReferencesInProjectAsync(
                        derivedType,
                        derivedType.ContainingAssembly.Project,
                        options,
                        cancellationToken);

                    // Filter for references that indirectly reference the original symbol
                    var filteredReferences = FilterIndirectReferences(derivedReferences, symbol);
                    indirectReferences.AddRange(filteredReferences);
                }
            }

            // Find interface implementation references
            if (symbol is ITypeSymbol typeSymbol && typeSymbol.TypeKind == TypeKind.Interface)
            {
                var implementers = await FindInterfaceImplementersAsync(typeSymbol, solution, cancellationToken);

                foreach (var implementer in implementers)
                {
                    var implementerReferences = await FindReferencesInProjectAsync(
                        implementer,
                        implementer.ContainingAssembly.Project,
                        options,
                        cancellationToken);

                    indirectReferences.AddRange(implementerReferences);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error finding indirect references for symbol: {SymbolName}", symbol.Name);
        }

        return indirectReferences;
    }

    /// <summary>
    /// Finds dynamic references through reflection and other dynamic access patterns.
    /// </summary>
    private async Task<List<CustomReferenceLocation>> FindDynamicReferencesAsync(
        ISymbol symbol,
        Solution solution,
        ReferenceFinderOptions options,
        CancellationToken cancellationToken)
    {
        var dynamicReferences = new List<CustomReferenceLocation>();

        try
        {
            // Get all documents in the solution
            var documents = solution.Projects
                .SelectMany(p => p.Documents)
                .Where(doc => doc.FilePath?.EndsWith(".cs", StringComparison.OrdinalIgnoreCase) == true);

            // Process documents in parallel
            var tasks = documents.Select(async document =>
            {
                await _processingSemaphore.WaitAsync(cancellationToken);
                try
                {
                    return await FindDynamicReferencesInDocumentAsync(symbol, document, options, cancellationToken);
                }
                finally
                {
                    _processingSemaphore.Release();
                }
            });

            var documentResults = await Task.WhenAll(tasks);
            dynamicReferences.AddRange(documentResults.SelectMany(list => list));
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error finding dynamic references for symbol: {SymbolName}", symbol.Name);
        }

        return dynamicReferences;
    }

    /// <summary>
    /// Finds reflection-specific references.
    /// </summary>
    private async Task<List<CustomReferenceLocation>> FindReflectionReferencesAsync(
        ISymbol symbol,
        Solution solution,
        ReferenceFinderOptions options,
        CancellationToken cancellationToken)
    {
        var reflectionReferences = new List<CustomReferenceLocation>();

        try
        {
            // Use DynamicAccessDetector to find reflection usage
            var compilations = solution.Projects.Select(p => p.GetCompilationAsync(cancellationToken)).ToArray();
            await Task.WhenAll(compilations);

            foreach (var compilationTask in compilations)
            {
                if (compilationTask.Result != null)
                {
                    var reflectionInfo = await _dynamicAccessDetector.DetectReflectionUsageAsync(
                        symbol,
                        compilationTask.Result,
                        cancellationToken);

                    if (reflectionInfo?.HasAnyReflectionUsage == true)
                    {
                        // Create reference locations for reflection usage
                        var reflectionLocations = await CreateReflectionReferenceLocationsAsync(
                            symbol,
                            compilationTask.Result,
                            reflectionInfo,
                            cancellationToken);

                        reflectionReferences.AddRange(reflectionLocations);
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error finding reflection references for symbol: {SymbolName}", symbol.Name);
        }

        return reflectionReferences;
    }

    /// <summary>
    /// Creates a reference location from a Roslyn location.
    /// </summary>
    private async Task<CustomReferenceLocation?> CreateReferenceLocationAsync(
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

            var referenceLocation = new CustomReferenceLocation
            {
                FilePath = filePath,
                LineNumber = lineSpan.StartLinePosition.Line + 1,
                ColumnNumber = lineSpan.StartLinePosition.Character + 1,
                Text = syntaxNode.ToString(),
                ProjectName = ExtractProjectNameFromPath(lineSpan.Path),
                Context = GetContext(syntaxNode, root),
                IsDefinition = symbol.Equals(symbolInfo?.Symbol),
                IsGeneratedCode = IsGeneratedCode(filePath),
                IsTestCode = IsTestCode(lineSpan.Path),
                ReferenceType = DetermineReferenceType(syntaxNode, semanticModel)
            };

            // Add metadata
            referenceLocation.AddMetadata("LocationKind", location.Kind.ToString());
            referenceLocation.AddMetadata("SyntaxKind", syntaxNode.Kind().ToString());

            if (symbolInfo != null)
            {
                referenceLocation.AddMetadata("CandidateSymbols", symbolInfo.CandidateSymbols.Length);
            }

            return referenceLocation;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error creating reference location");
            return null;
        }
    }

    /// <summary>
    /// Determines if a location should be included based on options.
    /// </summary>
    private bool ShouldIncludeLocation(Location location, ReferenceFinderOptions options)
    {
        var lineSpan = location.GetLineSpan();
        var filePath = lineSpan.Path;

        // Skip generated code if not included
        if (!options.IncludeGeneratedCode && IsGeneratedCode(filePath))
        {
            return false;
        }

        // Skip test code if not included
        if (!options.IncludeTestCode && IsTestCode(filePath))
        {
            return false;
        }

        // Skip external files if not included
        if (!options.IncludeExternalFiles && IsExternalFile(filePath))
        {
            return false;
        }

        return true;
    }

    /// <summary>
    /// Gets the context around a syntax node.
    /// </summary>
    private static string GetContext(SyntaxNode node, SyntaxNode root)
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
    private static bool IsGeneratedCode(string filePath)
    {
        return filePath.EndsWith(".g.cs", StringComparison.OrdinalIgnoreCase) ||
               filePath.EndsWith(".generated.cs", StringComparison.OrdinalIgnoreCase) ||
               filePath.Contains("Generated", StringComparison.OrdinalIgnoreCase) ||
               filePath.Contains("obj/", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Determines if a file or project is test code.
    /// </summary>
    private static bool IsTestCode(string projectNameOrFilePath)
    {
        return projectNameOrFilePath.Contains("Test", StringComparison.OrdinalIgnoreCase) ||
               projectNameOrFilePath.Contains("Tests", StringComparison.OrdinalIgnoreCase) ||
               projectNameOrFilePath.EndsWith(".Tests", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Determines if a file is external to the solution.
    /// </summary>
    private static bool IsExternalFile(string filePath)
    {
        return filePath.Contains("packages/", StringComparison.OrdinalIgnoreCase) ||
               filePath.Contains("nuget/", StringComparison.OrdinalIgnoreCase) ||
               filePath.Contains("/extern/", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Determines the type of reference.
    /// </summary>
    private static ReferenceType DetermineReferenceType(SyntaxNode node, SemanticModel? semanticModel)
    {
        try
        {
            var nodeText = node.ToString();

            // Check for reflection patterns
            if (nodeText.Contains("GetType") || nodeText.Contains("GetMethod") ||
                nodeText.Contains("GetProperty") || nodeText.Contains("Activator") ||
                nodeText.Contains("Invoke") || nodeText.Contains("LoadFrom"))
            {
                return ReferenceType.Reflection;
            }

            // Check for dependency injection patterns
            if (nodeText.Contains("Inject") || nodeText.Contains("FromServices") ||
                nodeText.Contains("ServiceProvider") || nodeText.Contains("services.Add"))
            {
                return ReferenceType.DependencyInjection;
            }

            // Check for serialization patterns
            if (nodeText.Contains("Serializable") || nodeText.Contains("JsonProperty") ||
                nodeText.Contains("DataContract") || nodeText.Contains("XmlAttribute"))
            {
                return ReferenceType.Serialization;
            }

            // Check for configuration patterns
            if (nodeText.Contains("Configuration") || nodeText.Contains("Config") ||
                nodeText.Contains("Settings") || nodeText.Contains("Options"))
            {
                return ReferenceType.Configuration;
            }

            return ReferenceType.Direct;
        }
        catch
        {
            return ReferenceType.Unknown;
        }
    }

    /// <summary>
    /// Categorizes references by type and other criteria.
    /// </summary>
    private Dictionary<ReferenceCategory, List<CustomReferenceLocation>> CategorizeReferences(
        IEnumerable<CustomReferenceLocation> references,
        ReferenceFinderOptions options)
    {
        var categorized = new Dictionary<ReferenceCategory, List<CustomReferenceLocation>>();

        foreach (var reference in references)
        {
            var category = DetermineReferenceCategory(reference, options);

            if (!categorized.ContainsKey(category))
            {
                categorized[category] = new List<CustomReferenceLocation>();
            }

            categorized[category].Add(reference);
        }

        return categorized;
    }

    /// <summary>
    /// Determines the category of a reference.
    /// </summary>
    private static ReferenceCategory DetermineReferenceCategory(CustomReferenceLocation reference, ReferenceFinderOptions options)
    {
        if (reference.IsGeneratedCode)
        {
            return ReferenceCategory.GeneratedCode;
        }

        if (reference.IsTestCode)
        {
            return ReferenceCategory.TestCode;
        }

        if (reference.IsDefinition)
        {
            return ReferenceCategory.Definition;
        }

        return reference.ReferenceType switch
        {
            ReferenceType.Reflection => ReferenceCategory.Reflection,
            ReferenceType.DependencyInjection => ReferenceCategory.DependencyInjection,
            ReferenceType.Serialization => ReferenceCategory.Serialization,
            ReferenceType.Configuration => ReferenceCategory.Configuration,
            _ => ReferenceCategory.DirectUsage
        };
    }

    /// <summary>
    /// Calculates reference statistics.
    /// </summary>
    private ReferenceStatistics CalculateReferenceStatistics(ReferenceAnalysisResult result)
    {
        var allReferences = result.GetAllReferences();

        return new ReferenceStatistics
        {
            TotalReferences = allReferences.Count(),
            DirectReferences = result.DirectReferences.Count,
            IndirectReferences = result.IndirectReferences?.Count ?? 0,
            DynamicReferences = result.DynamicReferences?.Count ?? 0,
            ReflectionReferences = result.ReflectionReferences?.Count ?? 0,
            UniqueFiles = allReferences.Select(r => r.FilePath).Distinct().Count(),
            UniqueProjects = allReferences.Select(r => r.ProjectName).Distinct().Count(),
            ReferenceTypes = allReferences.GroupBy(r => r.ReferenceType).ToDictionary(g => g.Key, g => g.Count())
        };
    }

    /// <summary>
    /// Applies reference filters.
    /// </summary>
    private IEnumerable<CustomReferenceLocation> ApplyReferenceFilters(
        IEnumerable<CustomReferenceLocation> references,
        IEnumerable<ReferenceFilter> filters)
    {
        var filteredReferences = references.AsEnumerable();

        foreach (var filter in filters)
        {
            filteredReferences = filter.Apply(filteredReferences);
        }

        return filteredReferences;
    }

    /// <summary>
    /// Calculates overall confidence level for the reference analysis.
    /// </summary>
    private ConfidenceLevel CalculateOverallReferenceConfidence(
        ISymbol symbol,
        ReferenceAnalysisResult result,
        ReferenceFinderOptions options)
    {
        try
        {
            var allReferences = result.GetAllReferences().ToList();
            var hasReferences = allReferences.Any();
            var hasDynamicReferences = (result.DynamicReferences?.Any() == true) ||
                                      (result.ReflectionReferences?.Any() == true);

            // Check for compiler-generated symbols
            var isCompilerGenerated = symbol.IsImplicitlyDeclared;

            // Check accessibility
            var accessibility = _semanticAnalyzer.GetAccessibility(symbol);

            // Calculate confidence based on multiple factors
            if (hasReferences && !hasDynamicReferences && !isCompilerGenerated)
            {
                return ConfidenceLevel.High;
            }

            if (hasDynamicReferences || isCompilerGenerated)
            {
                return ConfidenceLevel.Medium;
            }

            if (!hasReferences && accessibility == Core.Models.Enums.Accessibility.Public)
            {
                return ConfidenceLevel.Low; // Public symbols might be used externally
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
    /// Generates a cache key for symbol reference caching.
    /// </summary>
    private static string GenerateCacheKey(ISymbol symbol, Solution solution)
    {
        var symbolId = symbol.GetDocumentationCommentId() ?? symbol.Name;
        var solutionHash = solution.FilePath?.GetHashCode() ?? 0;
        return $"{symbolId}_{solutionHash}";
    }

    /// <summary>
    /// Estimates cache memory usage in bytes.
    /// </summary>
    private long EstimateCacheMemoryUsage()
    {
        // Rough estimation: each reference location ~200 bytes
        return _referenceCache.Values.Sum(list => list.Count * 200L);
    }

    /// <summary>
    /// Gets projects that contain the symbol.
    /// </summary>
    private static List<Project> GetProjectsContainingSymbol(ISymbol symbol, Solution solution)
    {
        var projects = new List<Project>();

        foreach (var location in symbol.Locations)
        {
            if (location.IsInSource)
            {
                var document = solution.GetDocument(location.SourceTree);
                if (document?.Project != null)
                {
                    projects.Add(document.Project);
                }
            }
        }

        return projects.Distinct().ToList();
    }

    /// <summary>
    /// Analyzes dependency chain between projects.
    /// </summary>
    private static List<string> AnalyzeDependencyChain(
        List<Project> sourceProjects,
        List<string> targetProjects,
        Solution solution)
    {
        var chain = new List<string>();

        // Simple implementation: add source projects first, then target projects
        chain.AddRange(sourceProjects.Select(p => p.Name));
        chain.AddRange(targetProjects.Except(sourceProjects.Select(p => p.Name)));

        return chain;
    }

    /// <summary>
    /// Filters indirect references to find those that actually reference the original symbol.
    /// </summary>
    private static List<CustomReferenceLocation> FilterIndirectReferences(
        List<CustomReferenceLocation> derivedReferences,
        ISymbol originalSymbol)
    {
        // This is a simplified implementation
        // In a real scenario, you would need to analyze the semantic model
        // to determine if the derived reference actually uses the original symbol
        return derivedReferences.Where(r => r.ReferenceType != ReferenceType.Unknown).ToList();
    }

    /// <summary>
    /// Finds interface implementers.
    /// </summary>
    private async Task<List<INamedTypeSymbol>> FindInterfaceImplementersAsync(
        ITypeSymbol interfaceSymbol,
        Solution solution,
        CancellationToken cancellationToken)
    {
        var implementers = new List<INamedTypeSymbol>();

        try
        {
            var namedTypeSymbol = interfaceSymbol as INamedTypeSymbol;
            if (namedTypeSymbol != null)
            {
                var implementations = await SymbolFinder.FindImplementationsAsync(namedTypeSymbol, solution);
                implementers.AddRange(implementations.OfType<INamedTypeSymbol>());
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error finding interface implementers for: {InterfaceName}", interfaceSymbol.Name);
        }

        return implementers;
    }

    /// <summary>
    /// Finds dynamic references in a specific document.
    /// </summary>
    private async Task<List<CustomReferenceLocation>> FindDynamicReferencesInDocumentAsync(
        ISymbol symbol,
        Document document,
        ReferenceFinderOptions options,
        CancellationToken cancellationToken)
    {
        var references = new List<CustomReferenceLocation>();

        try
        {
            var syntaxTree = await document.GetSyntaxTreeAsync(cancellationToken);
            if (syntaxTree == null)
            {
                return references;
            }

            var root = await syntaxTree.GetRootAsync(cancellationToken);
            var semanticModel = await document.GetSemanticModelAsync(cancellationToken);

            if (semanticModel == null)
            {
                return references;
            }

            // Look for string-based references to the symbol
            var stringReferences = root.DescendantNodes()
                .OfType<LiteralExpressionSyntax>()
                .Where(node => node.Token.ValueText == symbol.Name)
                .Select(node => CreateStringReferenceLocation(node, syntaxTree, semanticModel));

            references.AddRange(stringReferences.Where(loc => loc != null));

            // Look for reflection-based references
            var reflectionReferences = root.DescendantNodes()
                .Where(node => IsReflectionReference(node, symbol.Name))
                .Select(node => CreateReflectionReferenceLocation(node, syntaxTree, semanticModel));

            references.AddRange(reflectionReferences.Where(loc => loc != null));
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error finding dynamic references in document: {DocumentPath}", document.FilePath);
        }

        return references;
    }

    /// <summary>
    /// Creates reference locations for reflection usage.
    /// </summary>
    private async Task<List<CustomReferenceLocation>> CreateReflectionReferenceLocationsAsync(
        ISymbol symbol,
        Compilation compilation,
        ReflectionUsageInfo reflectionInfo,
        CancellationToken cancellationToken)
    {
        var locations = new List<CustomReferenceLocation>();

        try
        {
            // Find all syntax trees that might contain reflection references
            foreach (var syntaxTree in compilation.SyntaxTrees)
            {
                if (!ShouldIncludeLocation(Location.None, new ReferenceFinderOptions()))
                {
                    continue;
                }

                var root = await syntaxTree.GetRootAsync(cancellationToken);
                var semanticModel = compilation.GetSemanticModel(syntaxTree);

                if (semanticModel != null)
                {
                    var reflectionNodes = root.DescendantNodes()
                        .Where(node => IsReflectionReference(node, symbol.Name));

                    foreach (var node in reflectionNodes)
                    {
                        var location = await CreateReferenceLocationAsync(
                            node.GetLocation(),
                            symbol,
                            document.Project.Solution,
                            cancellationToken);

                        if (location != null)
                        {
                            location.ReferenceType = ReferenceType.Reflection;
                            location.AddMetadata("ReflectionInfo", reflectionInfo);
                            locations.Add(location);
                        }
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error creating reflection reference locations for symbol: {SymbolName}", symbol.Name);
        }

        return locations;
    }

    /// <summary>
    /// Checks if a syntax node represents a reflection reference.
    /// </summary>
    private static bool IsReflectionReference(SyntaxNode node, string symbolName)
    {
        var nodeText = node.ToString();

        return nodeText.Contains("GetType") && nodeText.Contains(symbolName) ||
               nodeText.Contains("GetMethod") && nodeText.Contains($"\"{symbolName}\"") ||
               nodeText.Contains("GetProperty") && nodeText.Contains($"\"{symbolName}\"") ||
               nodeText.Contains("Activator") && nodeText.Contains(symbolName) ||
               nodeText.Contains("InvokeMember") && nodeText.Contains($"\"{symbolName}\"");
    }

    /// <summary>
    /// Creates a string-based reference location.
    /// </summary>
    private static CustomReferenceLocation? CreateStringReferenceLocation(
        LiteralExpressionSyntax node,
        SyntaxTree syntaxTree,
        SemanticModel semanticModel)
    {
        try
        {
            var location = node.GetLocation();
            var lineSpan = location.GetLineSpan();

            return new CustomReferenceLocation
            {
                FilePath = lineSpan.Path,
                LineNumber = lineSpan.StartLinePosition.Line + 1,
                ColumnNumber = lineSpan.StartLinePosition.Character + 1,
                Text = node.ToString(),
                ProjectName = ExtractProjectNameFromPath(lineSpan.Path),
                Context = GetContext(node, syntaxTree.GetRoot()),
                ReferenceType = ReferenceType.Reflection,
                IsGeneratedCode = IsGeneratedCode(lineSpan.Path),
                IsTestCode = IsTestCode(lineSpan.Path)
            };
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Creates a reflection-based reference location.
    /// </summary>
    private static CustomReferenceLocation? CreateReflectionReferenceLocation(
        SyntaxNode node,
        SyntaxTree syntaxTree,
        SemanticModel semanticModel)
    {
        try
        {
            var location = node.GetLocation();
            var lineSpan = location.GetLineSpan();

            return new CustomReferenceLocation
            {
                FilePath = lineSpan.Path,
                LineNumber = lineSpan.StartLinePosition.Line + 1,
                ColumnNumber = lineSpan.StartLinePosition.Character + 1,
                Text = node.ToString(),
                ProjectName = ExtractProjectNameFromPath(lineSpan.Path),
                Context = GetContext(node, syntaxTree.GetRoot()),
                ReferenceType = ReferenceType.Reflection,
                IsGeneratedCode = IsGeneratedCode(lineSpan.Path),
                IsTestCode = IsTestCode(lineSpan.Path)
            };
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Handles project-specific reference analysis.
    /// </summary>
    private async Task HandleProjectSpecificReferencesAsync(
        ISymbol symbol,
        Project project,
        List<CustomReferenceLocation> references,
        ReferenceFinderOptions options,
        CancellationToken cancellationToken)
    {
        try
        {
            // Handle partial classes
            if (symbol.ContainingType is INamedTypeSymbol namedType &&
                namedType.DeclaringSyntaxReferences.Any(s =>
                    s.GetSyntax().IsKind(Microsoft.CodeAnalysis.CSharp.SyntaxKind.ClassDeclaration) &&
                    ((ClassDeclarationSyntax)s.GetSyntax()).Modifiers.Any(m => m.IsKind(Microsoft.CodeAnalysis.CSharp.SyntaxKind.PartialKeyword))))
            {
                var partialReferences = await FindPartialClassReferencesAsync(
                    symbol, project, options, cancellationToken);
                references.AddRange(partialReferences);
            }

            // Handle generated code references
            if (options.IncludeGeneratedCode)
            {
                var generatedReferences = await FindGeneratedCodeReferencesAsync(
                    symbol, project, options, cancellationToken);
                references.AddRange(generatedReferences);
            }

            // Handle extern methods
            if (symbol is IMethodSymbol method && method.IsExtern)
            {
                var externReferences = await FindExternMethodReferencesAsync(
                    symbol, project, options, cancellationToken);
                references.AddRange(externReferences);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error handling project-specific references for symbol: {SymbolName}", symbol.Name);
        }
    }

    /// <summary>
    /// Finds references in partial class files.
    /// </summary>
    private async Task<List<CustomReferenceLocation>> FindPartialClassReferencesAsync(
        ISymbol symbol,
        Project project,
        ReferenceFinderOptions options,
        CancellationToken cancellationToken)
    {
        var references = new List<CustomReferenceLocation>();

        try
        {
            // Find all partial class documents
            var containingType = symbol.ContainingType;
            if (containingType == null) return references;

            var candidateDocuments = project.Documents
                .Where(doc => doc.FilePath?.EndsWith(".cs", StringComparison.OrdinalIgnoreCase) == true)
                .ToList();

            var partialDocuments = new List<Document>();
            foreach (var doc in candidateDocuments)
            {
                if (await IsPartialClassDocument(doc, containingType.Name, cancellationToken))
                {
                    partialDocuments.Add(doc);
                }
            }

            foreach (var document in partialDocuments)
            {
                var docReferences = await FindReferencesInDocumentAsync(
                    symbol, document, options, cancellationToken);
                references.AddRange(docReferences);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error finding partial class references for symbol: {SymbolName}", symbol.Name);
        }

        return references;
    }

    /// <summary>
    /// Finds references in generated code.
    /// </summary>
    private async Task<List<CustomReferenceLocation>> FindGeneratedCodeReferencesAsync(
        ISymbol symbol,
        Project project,
        ReferenceFinderOptions options,
        CancellationToken cancellationToken)
    {
        var references = new List<CustomReferenceLocation>();

        try
        {
            var generatedDocuments = project.Documents
                .Where(doc => doc.FilePath != null && IsGeneratedCode(doc.FilePath));

            foreach (var document in generatedDocuments)
            {
                var docReferences = await FindReferencesInDocumentAsync(
                    symbol, document, options, cancellationToken);
                references.AddRange(docReferences);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error finding generated code references for symbol: {SymbolName}", symbol.Name);
        }

        return references;
    }

    /// <summary>
    /// Finds references to extern methods.
    /// </summary>
    private async Task<List<CustomReferenceLocation>> FindExternMethodReferencesAsync(
        ISymbol symbol,
        Project project,
        ReferenceFinderOptions options,
        CancellationToken cancellationToken)
    {
        var references = new List<CustomReferenceLocation>();

        try
        {
            // For extern methods, look for DllImport attributes and P/Invoke usage
            var documents = project.Documents
                .Where(doc => doc.FilePath?.EndsWith(".cs", StringComparison.OrdinalIgnoreCase) == true);

            foreach (var document in documents)
            {
                var externReferences = await FindDllImportReferencesAsync(
                    symbol, document, options, cancellationToken);
                references.AddRange(externReferences);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error finding extern method references for symbol: {SymbolName}", symbol.Name);
        }

        return references;
    }

    /// <summary>
    /// Checks if a document contains a partial class with the specified name.
    /// </summary>
    private async Task<bool> IsPartialClassDocument(
        Document document,
        string className,
        CancellationToken cancellationToken)
    {
        try
        {
            var syntaxTree = await document.GetSyntaxTreeAsync(cancellationToken);
            if (syntaxTree == null) return false;

            var root = await syntaxTree.GetRootAsync(cancellationToken);
            var classDeclarations = root.DescendantNodes()
                .OfType<ClassDeclarationSyntax>()
                .Where(cls => cls.Identifier.Text == className && cls.Modifiers.Any(m => m.IsKind(SyntaxKind.PartialKeyword)));

            return classDeclarations.Any();
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Finds DllImport references for extern methods.
    /// </summary>
    private async Task<List<CustomReferenceLocation>> FindDllImportReferencesAsync(
        ISymbol symbol,
        Document document,
        ReferenceFinderOptions options,
        CancellationToken cancellationToken)
    {
        var references = new List<CustomReferenceLocation>();

        try
        {
            var syntaxTree = await document.GetSyntaxTreeAsync(cancellationToken);
            if (syntaxTree == null) return references;

            var root = await syntaxTree.GetRootAsync(cancellationToken);
            var methodDeclarations = root.DescendantNodes()
                .OfType<MethodDeclarationSyntax>()
                .Where(method => method.Identifier.Text == symbol.Name &&
                               method.AttributeLists.Any(attrs =>
                                   attrs.Attributes.Any(attr =>
                                       attr.Name.ToString().Contains("DllImport"))));

            foreach (var method in methodDeclarations)
            {
                var location = await CreateReferenceLocationAsync(
                    method.GetLocation(),
                    symbol,
                    document.Project.Solution,
                    cancellationToken);

                if (location != null)
                {
                    location.ReferenceType = ReferenceType.Configuration; // Treat extern as configuration-based
                    references.Add(location);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error finding DllImport references in document: {DocumentPath}", document.FilePath);
        }

        return references;
    }

    /// <summary>
    /// Finds references in a specific document.
    /// </summary>
    private async Task<List<CustomReferenceLocation>> FindReferencesInDocumentAsync(
        ISymbol symbol,
        Document document,
        ReferenceFinderOptions options,
        CancellationToken cancellationToken)
    {
        var references = new List<CustomReferenceLocation>();

        try
        {
            var syntaxTree = await document.GetSyntaxTreeAsync(cancellationToken);
            if (syntaxTree == null) return references;

            var root = await syntaxTree.GetRootAsync(cancellationToken);
            var semanticModel = await document.GetSemanticModelAsync(cancellationToken);

            // Find all identifier nodes that match the symbol name
            var identifierNodes = root.DescendantNodes()
                .OfType<IdentifierNameSyntax>()
                .Where(id => id.Identifier.Text == symbol.Name);

            foreach (var identifier in identifierNodes)
            {
                var symbolInfo = semanticModel.GetSymbolInfo(identifier);
                if (symbolInfo.Symbol?.Equals(symbol) == true ||
                    symbolInfo.CandidateSymbols.Any(s => s.Equals(symbol)))
                {
                    var location = await CreateReferenceLocationAsync(
                        identifier.GetLocation(),
                        symbol,
                        document.Project.Solution,
                        cancellationToken);

                    if (location != null)
                    {
                        references.Add(location);
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error finding references in document: {DocumentPath}", document.FilePath);
        }

        return references;
    }

    #endregion
}

/// <summary>
/// Interface for comprehensive reference finding operations.
/// </summary>
public interface IReferenceFinder
{
    /// <summary>
    /// Finds all references to a symbol across the entire solution with comprehensive analysis.
    /// </summary>
    /// <param name="symbol">The symbol to find references for.</param>
    /// <param name="solution">The solution context.</param>
    /// <param name="options">Reference finding options.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Comprehensive reference analysis result.</returns>
    Task<ReferenceAnalysisResult> FindReferencesComprehensiveAsync(
        ISymbol symbol,
        Solution solution,
        ReferenceFinderOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Finds references in a specific project with optimized processing.
    /// </summary>
    /// <param name="symbol">The symbol to find references for.</param>
    /// <param name="project">The project to search in.</param>
    /// <param name="options">Reference finding options.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>References found in the specified project.</returns>
    Task<IEnumerable<CustomReferenceLocation>> FindReferencesInProjectAsync(
        ISymbol symbol,
        Project project,
        ReferenceFinderOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Finds cross-project references with dependency analysis.
    /// </summary>
    /// <param name="symbol">The symbol to find references for.</param>
    /// <param name="solution">The solution context.</param>
    /// <param name="options">Reference finding options.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Cross-project references with dependency information.</returns>
    Task<CrossProjectReferenceResult> FindCrossProjectReferencesAsync(
        ISymbol symbol,
        Solution solution,
        ReferenceFinderOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Optimized batch reference finding for multiple symbols.
    /// </summary>
    /// <param name="symbols">The symbols to find references for.</param>
    /// <param name="solution">The solution context.</param>
    /// <param name="options">Reference finding options.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Batch reference analysis results.</returns>
    Task<BatchReferenceResult> FindReferencesBatchAsync(
        IEnumerable<ISymbol> symbols,
        Solution solution,
        ReferenceFinderOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Clears the reference cache.
    /// </summary>
    void ClearCache();

    /// <summary>
    /// Gets cache statistics.
    /// </summary>
    /// <returns>Cache statistics.</returns>
    CacheStatistics GetCacheStatistics();
}

#region Supporting Classes and Enums

/// <summary>
/// Options for reference finding operations.
/// </summary>
public class ReferenceFinderOptions
{
    /// <summary>
    /// Gets or sets whether to include indirect references through inheritance.
    /// </summary>
    public bool IncludeIndirectReferences { get; set; } = true;

    /// <summary>
    /// Gets or sets whether to include dynamic references.
    /// </summary>
    public bool IncludeDynamicReferences { get; set; } = true;

    /// <summary>
    /// Gets or sets whether to include reflection references.
    /// </summary>
    public bool IncludeReflectionReferences { get; set; } = true;

    /// <summary>
    /// Gets or sets whether to include generated code references.
    /// </summary>
    public bool IncludeGeneratedCode { get; set; } = false;

    /// <summary>
    /// Gets or sets whether to include test code references.
    /// </summary>
    public bool IncludeTestCode { get; set; } = true;

    /// <summary>
    /// Gets or sets whether to include external file references.
    /// </summary>
    public bool IncludeExternalFiles { get; set; } = false;

    /// <summary>
    /// Gets or sets the maximum number of references to return.
    /// </summary>
    public int MaxReferences { get; set; } = 1000;

    /// <summary>
    /// Gets or sets reference filters to apply.
    /// </summary>
    public List<ReferenceFilter>? Filters { get; set; }

    /// <summary>
    /// Gets or sets whether to enable caching.
    /// </summary>
    public bool EnableCaching { get; set; } = true;

    /// <summary>
    /// Gets or sets the timeout for reference finding operations.
    /// </summary>
    public TimeSpan Timeout { get; set; } = TimeSpan.FromMinutes(5);
}

/// <summary>
/// Comprehensive reference analysis result.
/// </summary>
public class ReferenceAnalysisResult
{
    /// <summary>
    /// Gets or sets the symbol name.
    /// </summary>
    public string SymbolName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the fully qualified symbol name.
    /// </summary>
    public string FullyQualifiedName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the symbol kind.
    /// </summary>
    public CustomSymbolKind SymbolKind { get; set; }

    /// <summary>
    /// Gets or sets the direct references found.
    /// </summary>
    public List<CustomReferenceLocation> DirectReferences { get; set; } = new();

    /// <summary>
    /// Gets or sets the indirect references found.
    /// </summary>
    public List<CustomReferenceLocation>? IndirectReferences { get; set; }

    /// <summary>
    /// Gets or sets the dynamic references found.
    /// </summary>
    public List<CustomReferenceLocation>? DynamicReferences { get; set; }

    /// <summary>
    /// Gets or sets the reflection references found.
    /// </summary>
    public List<CustomReferenceLocation>? ReflectionReferences { get; set; }

    /// <summary>
    /// Gets or sets the categorized references.
    /// </summary>
    public Dictionary<ReferenceCategory, List<CustomReferenceLocation>> CategorizedReferences { get; set; } = new();

    /// <summary>
    /// Gets or sets the filtered references after applying filters.
    /// </summary>
    public IEnumerable<CustomReferenceLocation> FilteredReferences { get; set; } = new List<CustomReferenceLocation>();

    /// <summary>
    /// Gets or sets the reference statistics.
    /// </summary>
    public ReferenceStatistics? Statistics { get; set; }

    /// <summary>
    /// Gets or sets the overall confidence level.
    /// </summary>
    public ConfidenceLevel ConfidenceLevel { get; set; }

    /// <summary>
    /// Gets or sets the total reference count.
    /// </summary>
    public int TotalReferenceCount { get; set; }

    /// <summary>
    /// Gets or sets whether results were retrieved from cache.
    /// </summary>
    public bool HasCachedResults { get; set; }

    /// <summary>
    /// Gets or sets the analysis start time.
    /// </summary>
    public DateTime AnalysisStartTime { get; set; }

    /// <summary>
    /// Gets or sets the analysis end time.
    /// </summary>
    public DateTime AnalysisEndTime { get; set; }

    /// <summary>
    /// Gets or sets additional metadata.
    /// </summary>
    public Dictionary<string, object> Metadata { get; set; } = new();

    /// <summary>
    /// Gets all references from all categories.
    /// </summary>
    /// <returns>All references.</returns>
    public IEnumerable<CustomReferenceLocation> GetAllReferences()
    {
        var allReferences = new List<CustomReferenceLocation>();
        allReferences.AddRange(DirectReferences);

        if (IndirectReferences != null)
            allReferences.AddRange(IndirectReferences);

        if (DynamicReferences != null)
            allReferences.AddRange(DynamicReferences);

        if (ReflectionReferences != null)
            allReferences.AddRange(ReflectionReferences);

        return allReferences;
    }
}

/// <summary>
/// Cross-project reference analysis result.
/// </summary>
public class CrossProjectReferenceResult
{
    /// <summary>
    /// Gets or sets the symbol name.
    /// </summary>
    public string SymbolName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the list of analyzed projects.
    /// </summary>
    public List<string> AnalyzedProjects { get; set; } = new();

    /// <summary>
    /// Gets or sets the project-specific references.
    /// </summary>
    public Dictionary<string, List<CustomReferenceLocation>> ProjectReferences { get; set; } = new();

    /// <summary>
    /// Gets or sets the dependency chain between projects.
    /// </summary>
    public List<string> DependencyChain { get; set; } = new();

    /// <summary>
    /// Gets or sets additional metadata.
    /// </summary>
    public Dictionary<string, object> Metadata { get; set; } = new();
}

/// <summary>
/// Batch reference analysis result.
/// </summary>
public class BatchReferenceResult
{
    /// <summary>
    /// Gets or sets the total number of symbols to analyze.
    /// </summary>
    public int TotalSymbols { get; set; }

    /// <summary>
    /// Gets or sets the number of successfully processed symbols.
    /// </summary>
    public int ProcessedSymbols { get; set; }

    /// <summary>
    /// Gets or sets the analysis results per symbol.
    /// </summary>
    public Dictionary<string, ReferenceAnalysisResult> Results { get; set; } = new();

    /// <summary>
    /// Gets or sets any errors that occurred during batch processing.
    /// </summary>
    public List<string> Errors { get; set; } = new();

    /// <summary>
    /// Gets or sets the start time of the batch operation.
    /// </summary>
    public DateTime StartTime { get; set; }

    /// <summary>
    /// Gets or sets the end time of the batch operation.
    /// </summary>
    public DateTime EndTime { get; set; }

    /// <summary>
    /// Gets or sets the duration of the batch operation.
    /// </summary>
    public TimeSpan Duration { get; set; }

    /// <summary>
    /// Gets or sets whether the batch operation was successful.
    /// </summary>
    public bool Success { get; set; }
}

/// <summary>
/// Reference statistics.
/// </summary>
public class ReferenceStatistics
{
    /// <summary>
    /// Gets or sets the total number of references.
    /// </summary>
    public int TotalReferences { get; set; }

    /// <summary>
    /// Gets or sets the number of direct references.
    /// </summary>
    public int DirectReferences { get; set; }

    /// <summary>
    /// Gets or sets the number of indirect references.
    /// </summary>
    public int IndirectReferences { get; set; }

    /// <summary>
    /// Gets or sets the number of dynamic references.
    /// </summary>
    public int DynamicReferences { get; set; }

    /// <summary>
    /// Gets or sets the number of reflection references.
    /// </summary>
    public int ReflectionReferences { get; set; }

    /// <summary>
    /// Gets or sets the number of unique files containing references.
    /// </summary>
    public int UniqueFiles { get; set; }

    /// <summary>
    /// Gets or sets the number of unique projects containing references.
    /// </summary>
    public int UniqueProjects { get; set; }

    /// <summary>
    /// Gets or sets the count of references by type.
    /// </summary>
    public Dictionary<ReferenceType, int> ReferenceTypes { get; set; } = new();
}

/// <summary>
/// Cache statistics.
/// </summary>
public class CacheStatistics
{
    /// <summary>
    /// Gets or sets the number of cached symbols.
    /// </summary>
    public int CachedSymbolCount { get; set; }

    /// <summary>
    /// Gets or sets the total number of cached references.
    /// </summary>
    public int TotalCachedReferences { get; set; }

    /// <summary>
    /// Gets or sets the estimated memory usage in bytes.
    /// </summary>
    public long MemoryUsageEstimate { get; set; }
}

/// <summary>
/// Reference category for classification.
/// </summary>
public enum ReferenceCategory
{
    /// <summary>
    /// Direct code usage.
    /// </summary>
    DirectUsage,

    /// <summary>
    /// Reflection-based usage.
    /// </summary>
    Reflection,

    /// <summary>
    /// Dependency injection usage.
    /// </summary>
    DependencyInjection,

    /// <summary>
    /// Serialization usage.
    /// </summary>
    Serialization,

    /// <summary>
    /// Configuration-based usage.
    /// </summary>
    Configuration,

    /// <summary>
    /// Test code usage.
    /// </summary>
    TestCode,

    /// <summary>
    /// Generated code usage.
    /// </summary>
    GeneratedCode,

    /// <summary>
    /// Symbol definition.
    /// </summary>
    Definition
}

/// <summary>
/// Base class for reference filters.
/// </summary>
public abstract class ReferenceFilter
{
    /// <summary>
    /// Applies the filter to a collection of references.
    /// </summary>
    /// <param name="references">The references to filter.</param>
    /// <returns>The filtered references.</returns>
    public abstract IEnumerable<CustomReferenceLocation> Apply(IEnumerable<CustomReferenceLocation> references);
}

/// <summary>
/// Filters references by file path pattern.
/// </summary>
public class FilePathReferenceFilter : ReferenceFilter
{
    private readonly string _pattern;
    private readonly bool _exclude;

    /// <summary>
    /// Initializes a new instance of the <see cref="FilePathReferenceFilter"/> class.
    /// </summary>
    /// <param name="pattern">The file path pattern.</param>
    /// <param name="exclude">Whether to exclude matching patterns.</param>
    public FilePathReferenceFilter(string pattern, bool exclude = false)
    {
        _pattern = pattern ?? throw new ArgumentNullException(nameof(pattern));
        _exclude = exclude;
    }

    /// <inheritdoc />
    public override IEnumerable<CustomReferenceLocation> Apply(IEnumerable<CustomReferenceLocation> references)
    {
        if (_exclude)
        {
            return references.Where(r => !r.FilePath.Contains(_pattern, StringComparison.OrdinalIgnoreCase));
        }
        else
        {
            return references.Where(r => r.FilePath.Contains(_pattern, StringComparison.OrdinalIgnoreCase));
        }
    }
}

/// <summary>
/// Filters references by project name.
/// </summary>
public class ProjectReferenceFilter : ReferenceFilter
{
    private readonly string _projectName;
    private readonly bool _exclude;

    /// <summary>
    /// Initializes a new instance of the <see cref="ProjectReferenceFilter"/> class.
    /// </summary>
    /// <param name="projectName">The project name.</param>
    /// <param name="exclude">Whether to exclude the project.</param>
    public ProjectReferenceFilter(string projectName, bool exclude = false)
    {
        _projectName = projectName ?? throw new ArgumentNullException(nameof(projectName));
        _exclude = exclude;
    }

    /// <inheritdoc />
    public override IEnumerable<CustomReferenceLocation> Apply(IEnumerable<CustomReferenceLocation> references)
    {
        if (_exclude)
        {
            return references.Where(r => !r.ProjectName.Equals(_projectName, StringComparison.OrdinalIgnoreCase));
        }
        else
        {
            return references.Where(r => r.ProjectName.Equals(_projectName, StringComparison.OrdinalIgnoreCase));
        }
    }
}

/// <summary>
/// Filters references by reference type.
/// </summary>
public class ReferenceTypeFilter : ReferenceFilter
{
    private readonly ReferenceType _referenceType;
    private readonly bool _exclude;

    /// <summary>
    /// Initializes a new instance of the <see cref="ReferenceTypeFilter"/> class.
    /// </summary>
    /// <param name="referenceType">The reference type to filter by.</param>
    /// <param name="exclude">Whether to exclude the reference type.</param>
    public ReferenceTypeFilter(ReferenceType referenceType, bool exclude = false)
    {
        _referenceType = referenceType;
        _exclude = exclude;
    }

    /// <inheritdoc />
    public override IEnumerable<CustomReferenceLocation> Apply(IEnumerable<CustomReferenceLocation> references)
    {
        if (_exclude)
        {
            return references.Where(r => r.ReferenceType != _referenceType);
        }
        else
        {
            return references.Where(r => r.ReferenceType == _referenceType);
        }
    }
}

/// <summary>
/// Extension methods for ReferenceFinder.
/// </summary>
public static class ReferenceFinderExtensions
{
    /// <summary>
    /// Finds unused symbols by checking for references below a threshold.
    /// </summary>
    /// <param name="referenceFinder">The reference finder.</param>
    /// <param name="symbols">The symbols to check.</param>
    /// <param name="solution">The solution context.</param>
    /// <param name="maxReferences">Maximum references to consider a symbol unused.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Symbols considered unused.</returns>
    public static async Task<IEnumerable<ISymbol>> FindUnusedSymbolsAsync(
        this IReferenceFinder referenceFinder,
        IEnumerable<ISymbol> symbols,
        Solution solution,
        int maxReferences = 0,
        CancellationToken cancellationToken = default)
    {
        var unusedSymbols = new List<ISymbol>();

        foreach (var symbol in symbols)
        {
            try
            {
                var result = await referenceFinder.FindReferencesComprehensiveAsync(
                    symbol, solution, cancellationToken: cancellationToken);

                if (result.FilteredReferences.Count() <= maxReferences)
                {
                    unusedSymbols.Add(symbol);
                }
            }
            catch (Exception ex)
            {
                // Log error but continue processing other symbols
                Console.WriteLine($"Error analyzing symbol {symbol.Name}: {ex.Message}");
            }
        }

        return unusedSymbols;
    }

    /// <summary>
    /// Gets reference statistics for multiple symbols.
    /// </summary>
    /// <param name="referenceFinder">The reference finder.</param>
    /// <param name="symbols">The symbols to analyze.</param>
    /// <param name="solution">The solution context.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Statistics for each symbol.</returns>
    public static async Task<Dictionary<string, ReferenceStatistics>> GetReferenceStatisticsAsync(
        this IReferenceFinder referenceFinder,
        IEnumerable<ISymbol> symbols,
        Solution solution,
        CancellationToken cancellationToken = default)
    {
        var statistics = new Dictionary<string, ReferenceStatistics>();

        foreach (var symbol in symbols)
        {
            try
            {
                var result = await referenceFinder.FindReferencesComprehensiveAsync(
                    symbol, solution, cancellationToken: cancellationToken);

                if (result.Statistics != null)
                {
                    statistics[symbol.GetDocumentationCommentId() ?? symbol.Name] = result.Statistics;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting statistics for symbol {symbol.Name}: {ex.Message}");
            }
        }

        return statistics;
    }

    /// <summary>
    /// Extracts project name from file path.
    /// </summary>
    private static string ExtractProjectNameFromPath(string filePath)
    {
        if (string.IsNullOrEmpty(filePath))
            return "Unknown";

        var parts = filePath.Split('/', '\\');
        for (int i = parts.Length - 1; i >= 0; i--)
        {
            if (parts[i].EndsWith(".csproj", StringComparison.OrdinalIgnoreCase))
            {
                return Path.GetFileNameWithoutExtension(parts[i]);
            }
        }

        // Try to find the closest directory that might be a project
        var directories = filePath.Split('/', '\\');
        for (int i = directories.Length - 2; i >= 0; i--)
        {
            if (directories[i] is "src" or "Source" or "SourceCode")
            {
                if (i + 1 < directories.Length)
                    return directories[i + 1];
            }
        }

        return Path.GetFileName(Path.GetDirectoryName(filePath)) ?? "Unknown";
    }
}

#endregion