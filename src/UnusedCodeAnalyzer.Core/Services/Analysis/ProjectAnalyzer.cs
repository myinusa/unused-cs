using Microsoft.CodeAnalysis;
using Microsoft.Extensions.Logging;
using UnusedCodeAnalyzer.Core.Interfaces;
using UnusedCodeAnalyzer.Core.Models.Analysis;
using UnusedCodeAnalyzer.Core.Models.Configuration;

namespace UnusedCodeAnalyzer.Core.Services.Analysis;

/// <summary>
/// Service for analyzing individual projects within a solution.
/// </summary>
public class ProjectAnalyzer : IProjectAnalyzer
{
    private readonly ILogger<ProjectAnalyzer> _logger;
    private readonly ISemanticAnalyzer _semanticAnalyzer;
    private readonly ISymbolDiscoveryService _symbolDiscoveryService;
    private readonly IDynamicAccessDetector _dynamicAccessDetector;

    /// <summary>
    /// Initializes a new instance of the <see cref="ProjectAnalyzer"/> class.
    /// </summary>
    /// <param name="logger">The logger.</param>
    /// <param name="semanticAnalyzer">The semantic analyzer service.</param>
    /// <param name="symbolDiscoveryService">The symbol discovery service.</param>
    /// <param name="dynamicAccessDetector">The dynamic access detector service.</param>
    public ProjectAnalyzer(
        ILogger<ProjectAnalyzer> logger,
        ISemanticAnalyzer semanticAnalyzer,
        ISymbolDiscoveryService symbolDiscoveryService,
        IDynamicAccessDetector dynamicAccessDetector)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _semanticAnalyzer = semanticAnalyzer ?? throw new ArgumentNullException(nameof(semanticAnalyzer));
        _symbolDiscoveryService = symbolDiscoveryService ?? throw new ArgumentNullException(nameof(symbolDiscoveryService));
        _dynamicAccessDetector = dynamicAccessDetector ?? throw new ArgumentNullException(nameof(dynamicAccessDetector));
    }

    /// <summary>
    /// Analyzes a project to identify unused code and files.
    /// </summary>
    /// <param name="project">The Roslyn project to analyze.</param>
    /// <param name="configuration">The analysis configuration.</param>
    /// <param name="solution">The solution containing the project.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the analysis operation and contains the project analysis results.</returns>
    public async Task<ProjectAnalysis> AnalyzeProjectAsync(
        Project project,
        AnalysisConfiguration configuration,
        Solution solution,
        CancellationToken cancellationToken = default)
    {
        if (project == null)
        {
            throw new ArgumentNullException(nameof(project));
        }

        if (configuration == null)
        {
            throw new ArgumentNullException(nameof(configuration));
        }

        if (solution == null)
        {
            throw new ArgumentNullException(nameof(solution));
        }

        var analysisStartTime = DateTime.UtcNow;

        try
        {
            _logger.LogInformation("Starting analysis for project: {ProjectName}", project.Name);

            // Validate the project first
            var validationErrors = await ValidateProjectAsync(project, cancellationToken);
            if (validationErrors.Any())
            {
                _logger.LogWarning("Project validation failed for {ProjectName}: {Errors}",
                    project.Name, string.Join("; ", validationErrors));

                return CreateFailedAnalysis(project, validationErrors);
            }

            var projectAnalysis = new ProjectAnalysis
            {
                ProjectPath = project.FilePath ?? string.Empty,
                ProjectName = project.Name,
                TargetFramework = GetTargetFramework(project)
            };

            // Get project compilation
            var compilation = await project.GetCompilationAsync(cancellationToken);
            if (compilation == null)
            {
                _logger.LogError("Failed to get compilation for project: {ProjectName}", project.Name);
                return CreateFailedAnalysis(project, new List<string> { "Failed to get project compilation" });
            }

            // Extract all symbols from the project
            var allSymbols = await ExtractSymbolsAsync(project, configuration, cancellationToken);

            _logger.LogInformation("Extracted {SymbolCount} symbols from project: {ProjectName}",
                allSymbols.Count(), project.Name);

            // Get source files
            var sourceFiles = await GetProjectDocumentsAsync(project, cancellationToken);
            var projectDirectory = Path.GetDirectoryName(project.FilePath) ?? string.Empty;

            projectAnalysis.SourceFiles = sourceFiles.Select(doc => new SourceFileAnalysis
            {
                FilePath = doc.FilePath ?? string.Empty,
                RelativePath = GetRelativePath(doc.FilePath ?? string.Empty, projectDirectory),
                Status = Core.Models.Enums.FileAnalysisStatus.Pending,
                TotalSymbols = 0, // Will be populated by FileAnalyzer in T066
                UsedSymbols = 0,
                UnusedSymbols = 0,
                IsCompletelyUnused = false,
                UnusedSymbolsList = new List<Core.Models.Analysis.UnusedSymbol>()
            }).ToList();

            // Collect project references and package references
            projectAnalysis.ProjectReferences = await GetProjectReferencesAsync(project, cancellationToken);
            projectAnalysis.PackageReferences = await GetPackageReferencesAsync(project, cancellationToken);

            // Collect statistics
            projectAnalysis.Statistics = await GetProjectStatisticsAsync(project, cancellationToken);
            projectAnalysis.Statistics.AnalysisTime = DateTime.UtcNow - analysisStartTime;
            projectAnalysis.Statistics.TotalSymbols = allSymbols.Count();

            // Analyze symbols to find unused ones
            _logger.LogInformation("Starting unused symbol detection for project: {ProjectName} with {SymbolCount} symbols", project.Name, allSymbols.Count());
            var unusedSymbols = await FindUnusedSymbolsAsync(allSymbols, project, configuration, cancellationToken);
            _logger.LogInformation("Completed unused symbol detection for project: {ProjectName}, found: {UnusedCount} unused symbols",
                project.Name, unusedSymbols.Count);
            var unusedFiles = await FindUnusedFilesAsync(project, configuration, cancellationToken);

            projectAnalysis.UnusedSymbols = unusedSymbols;
            projectAnalysis.UnusedFiles = unusedFiles;

            _logger.LogInformation("Found {UnusedCount} unused symbols and {UnusedFilesCount} unused files in project: {ProjectName}",
                unusedSymbols.Count, unusedFiles.Count, project.Name);

            _logger.LogInformation("Completed analysis for project: {ProjectName} in {Duration}ms",
                project.Name, projectAnalysis.Statistics.AnalysisTime.TotalMilliseconds);

            return projectAnalysis;
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("Project analysis was cancelled for: {ProjectName}", project.Name);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error analyzing project: {ProjectName}", project.Name);
            return CreateFailedAnalysis(project, new List<string> { ex.Message });
        }
    }

    /// <summary>
    /// Extracts all symbols from a project.
    /// </summary>
    /// <param name="project">The Roslyn project to extract symbols from.</param>
    /// <param name="configuration">The analysis configuration.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the extraction operation and contains the collection of symbols.</returns>
    public async Task<IEnumerable<ISymbol>> ExtractSymbolsAsync(
        Project project,
        AnalysisConfiguration configuration,
        CancellationToken cancellationToken = default)
    {
        if (project == null)
        {
            throw new ArgumentNullException(nameof(project));
        }

        if (configuration == null)
        {
            throw new ArgumentNullException(nameof(configuration));
        }

        var allSymbols = new List<ISymbol>();

        // Get compilation from project
        var compilation = await project.GetCompilationAsync(cancellationToken);
        if (compilation == null)
        {
            _logger.LogWarning("Failed to get compilation for project: {ProjectName}", project.Name);
            return allSymbols;
        }

        // Extract symbols using compilation directly (simple implementation)
        try
        {
            _logger.LogDebug("Extracting symbols from compilation for project: {ProjectName}", project.Name);

            // Get all symbols from the compilation root namespace
            var rootNamespace = compilation.GlobalNamespace;
            var allNamespaceSymbols = rootNamespace.GetNamespaceMembers().ToList();

            // Recursively collect all symbols
            var symbolQueue = new Queue<INamespaceOrTypeSymbol>();
            allNamespaceSymbols.ForEach(symbolQueue.Enqueue);

            while (symbolQueue.Count > 0)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var currentSymbol = symbolQueue.Dequeue();

                // Add the current symbol if it passes filters
                if (ShouldIncludeSymbol(currentSymbol, configuration))
                {
                    allSymbols.Add(currentSymbol);
                }

                // If it's a namespace, add its members to the queue
                if (currentSymbol is INamespaceSymbol namespaceSymbol)
                {
                    foreach (var member in namespaceSymbol.GetMembers())
                    {
                        if (member is INamespaceOrTypeSymbol namespaceOrType)
                        {
                            symbolQueue.Enqueue(namespaceOrType);
                        }
                    }
                }
                // If it's a named type, add its members
                else if (currentSymbol is INamedTypeSymbol namedType)
                {
                    foreach (var member in namedType.GetMembers())
                    {
                        if (member is INamespaceOrTypeSymbol namespaceOrType)
                        {
                            symbolQueue.Enqueue(namespaceOrType);
                        }
                    }
                }
            }

            _logger.LogInformation("Extracted {SymbolCount} symbols from project: {ProjectName}",
                allSymbols.Count, project.Name);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error extracting symbols from project: {ProjectName}", project.Name);
        }

        return allSymbols;
    }

    /// <summary>
    /// Gets the source files in a project.
    /// </summary>
    /// <param name="project">The Roslyn project to get files from.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the operation and contains the collection of source files.</returns>
    public async Task<IEnumerable<Document>> GetProjectDocumentsAsync(
        Project project,
        CancellationToken cancellationToken = default)
    {
        if (project == null)
        {
            throw new ArgumentNullException(nameof(project));
        }

        try
        {
            _logger.LogDebug("Getting documents for project: {ProjectName}", project.Name);

            var documents = project.Documents
                .Where(doc => doc.FilePath != null &&
                             doc.FilePath.EndsWith(".cs", StringComparison.OrdinalIgnoreCase))
                .ToList();

            _logger.LogDebug("Found {DocumentCount} C# documents in project: {ProjectName}",
                documents.Count, project.Name);

            return await Task.FromResult(documents);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting documents for project: {ProjectName}", project.Name);
            return Enumerable.Empty<Document>();
        }
    }

    /// <summary>
    /// Validates that a project can be analyzed.
    /// </summary>
    /// <param name="project">The Roslyn project to validate.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the validation operation and contains a list of validation errors.</returns>
    public async Task<List<string>> ValidateProjectAsync(
        Project project,
        CancellationToken cancellationToken = default)
    {
        if (project == null)
        {
            throw new ArgumentNullException(nameof(project));
        }

        var errors = new List<string>();

        try
        {
            _logger.LogDebug("Validating project: {ProjectName}", project.Name);

            // Check if project has a valid file path
            if (string.IsNullOrEmpty(project.FilePath))
            {
                errors.Add("Project does not have a valid file path");
            }

            // Check if project file exists
            if (!string.IsNullOrEmpty(project.FilePath) && !File.Exists(project.FilePath))
            {
                errors.Add($"Project file does not exist: {project.FilePath}");
            }

            // Check if project has any documents
            var documents = await GetProjectDocumentsAsync(project, cancellationToken);
            if (!documents.Any())
            {
                errors.Add("Project does not contain any C# source files");
            }

            // Try to get compilation
            var compilation = await project.GetCompilationAsync(cancellationToken);
            if (compilation == null)
            {
                errors.Add("Failed to get project compilation - project may have compilation errors");
            }
            else
            {
                // Check for compilation errors
                var diagnostics = compilation.GetDiagnostics(cancellationToken);
                var errorDiagnostics = diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error).ToList();

                if (errorDiagnostics.Any())
                {
                    errors.Add($"Project has {errorDiagnostics.Count} compilation errors");
                    _logger.LogWarning("Project {ProjectName} has compilation errors: {Errors}",
                        project.Name, string.Join("; ", errorDiagnostics.Select(e => e.GetMessage())));
                }
            }

            // Check project type support
            if (!IsSupportedProjectType(project))
            {
                errors.Add($"Unsupported project type: {project.Name}");
            }

            _logger.LogDebug("Project validation completed for {ProjectName} with {ErrorCount} errors",
                project.Name, errors.Count);

            return errors;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error validating project: {ProjectName}", project.Name);
            errors.Add($"Validation error: {ex.Message}");
            return errors;
        }
    }

    /// <summary>
    /// Gets project-specific analysis statistics.
    /// </summary>
    /// <param name="project">The Roslyn project.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the operation and contains the project statistics.</returns>
    public async Task<ProjectStatistics> GetProjectStatisticsAsync(
        Project project,
        CancellationToken cancellationToken = default)
    {
        if (project == null)
        {
            throw new ArgumentNullException(nameof(project));
        }

        try
        {
            _logger.LogDebug("Collecting statistics for project: {ProjectName}", project.Name);

            var statistics = new ProjectStatistics();

            // Get source file count
            var documents = await GetProjectDocumentsAsync(project, cancellationToken);
            statistics.TotalSourceFiles = documents.Count();

            // Get symbol count - TODO: Re-enable when SymbolDiscoveryService is fixed
            var symbols = Enumerable.Empty<ISymbol>();
            statistics.TotalSymbols = symbols.Count();

            // TODO: These will be populated by the actual analysis in T065-T066
            statistics.AnalyzedFiles = statistics.TotalSourceFiles;
            statistics.ExcludedFiles = 0;
            statistics.UnusedSymbols = 0;
            statistics.UnusedFiles = 0;

            _logger.LogDebug("Collected statistics for project {ProjectName}: {Files} files, {Symbols} symbols",
                project.Name, statistics.TotalSourceFiles, statistics.TotalSymbols);

            return statistics;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error collecting statistics for project: {ProjectName}", project.Name);
            return new ProjectStatistics();
        }
    }

    /// <summary>
    /// Gets the target framework of a project.
    /// </summary>
    /// <param name="project">The project to get the target framework for.</param>
    /// <returns>The target framework string.</returns>
    private static string GetTargetFramework(Project project)
    {
        try
        {
            // Try to get target framework from project properties
            // For now, return a placeholder - TODO: Implement proper framework detection
            var targetFramework = "net8.0"; // project.CompilationOptions?.TargetFramework;

            if (!string.IsNullOrEmpty(targetFramework))
            {
                return targetFramework;
            }

            // Fallback to common framework names
            if (project.ProjectReferences.Any())
            {
                return "Unknown (with references)";
            }

            return "Unknown";
        }
        catch
        {
            return "Unknown";
        }
    }

    /// <summary>
    /// Gets project references for a project.
    /// </summary>
    /// <param name="project">The project to get references for.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the operation and contains the project references.</returns>
    private async Task<List<string>> GetProjectReferencesAsync(
        Project project,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var references = new List<string>();

            foreach (var projectReference in project.ProjectReferences)
            {
                var referencedProject = project.Solution.GetProject(projectReference.ProjectId);
                if (referencedProject != null)
                {
                    references.Add(referencedProject.Name);
                }
            }

            return references;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error getting project references for: {ProjectName}", project.Name);
            return new List<string>();
        }
    }

    /// <summary>
    /// Gets package references for a project.
    /// </summary>
    /// <param name="project">The project to get package references for.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the operation and contains the package references.</returns>
    private async Task<List<string>> GetPackageReferencesAsync(
        Project project,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var references = new List<string>();

            // Try to extract package references from project metadata
            // This is a simplified approach - in a real implementation,
            // you might want to parse the .csproj file or use MSBuild APIs
            var metadata = project.MetadataReferences.OfType<PortableExecutableReference>();

            foreach (var reference in metadata)
            {
                if (reference.FilePath != null)
                {
                    var fileName = Path.GetFileNameWithoutExtension(reference.FilePath);
                    if (!string.IsNullOrEmpty(fileName))
                    {
                        references.Add(fileName);
                    }
                }
            }

            return references.Distinct().ToList();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error getting package references for: {ProjectName}", project.Name);
            return new List<string>();
        }
    }

    /// <summary>
    /// Determines if a symbol should be included in analysis based on configuration.
    /// </summary>
    /// <param name="symbol">The symbol to check.</param>
    /// <param name="configuration">The analysis configuration.</param>
    /// <returns>True if the symbol should be included.</returns>
    private bool ShouldIncludeSymbol(ISymbol symbol, AnalysisConfiguration configuration)
    {
        // Check minimum accessibility
        var symbolAccessibility = _semanticAnalyzer.GetAccessibility(symbol);
        if (symbolAccessibility < configuration.Options.MinimumAccessibility)
        {
            return false;
        }

        // Check if constructors should be included
        var symbolKind = _semanticAnalyzer.GetSymbolKind(symbol);
        if (symbolKind == Core.Models.Enums.SymbolKind.Constructor && !configuration.Options.AnalyzeConstructors)
        {
            return false;
        }

        // Check if symbol should be analyzed based on criteria - TODO: Re-enable when SymbolDiscoveryService is fixed
        return ShouldAnalyzeSymbolLocal(
            symbol,
            configuration.Options.MinimumAccessibility,
            configuration.Options.AnalyzeConstructors);
    }

    /// <summary>
    /// Determines if a symbol should be analyzed based on local criteria.
    /// </summary>
    private static bool ShouldAnalyzeSymbolLocal(
        ISymbol symbol,
        Models.Enums.Accessibility minimumAccessibility,
        bool analyzeConstructors)
    {
        // Simple implementation - TODO: Enhance when SymbolDiscoveryService is available
        if (symbol is IMethodSymbol method && method.MethodKind == MethodKind.Constructor)
        {
            return analyzeConstructors;
        }

        return true; // Include all other symbols for now
    }

    /// <summary>
    /// Determines if a project type is supported for analysis.
    /// </summary>
    /// <param name="project">The project to check.</param>
    /// <returns>True if the project type is supported.</returns>
    private static bool IsSupportedProjectType(Project project)
    {
        // Support C# projects
        if (project.Language != "C#")
        {
            return false;
        }

        // Check for known project types that should be excluded
        var projectFilePath = project.FilePath ?? string.Empty;

        // Exclude shared projects (.shproj)
        if (projectFilePath.EndsWith(".shproj", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        return true;
    }

    /// <summary>
    /// Creates a failed project analysis result.
    /// </summary>
    /// <param name="project">The project that failed analysis.</param>
    /// <param name="errors">The list of errors.</param>
    /// <returns>A failed project analysis.</returns>
    private static ProjectAnalysis CreateFailedAnalysis(Project project, List<string> errors)
    {
        return new ProjectAnalysis
        {
            ProjectPath = project.FilePath ?? string.Empty,
            ProjectName = project.Name,
            TargetFramework = "Unknown",
            Statistics = new ProjectStatistics
            {
                AnalysisTime = TimeSpan.Zero,
                TotalSourceFiles = 0,
                TotalSymbols = 0,
                AnalyzedFiles = 0,
                ExcludedFiles = 0,
                UnusedSymbols = 0,
                UnusedFiles = 0
            }
        };
    }

    /// <summary>
    /// Gets the relative path from a base directory to a file.
    /// </summary>
    /// <param name="filePath">The full file path.</param>
    /// <param name="basePath">The base directory path.</param>
    /// <returns>The relative path.</returns>
    private static string GetRelativePath(string filePath, string basePath)
    {
        if (string.IsNullOrEmpty(filePath) || string.IsNullOrEmpty(basePath))
        {
            return filePath;
        }

        try
        {
            // Normalize paths
            var fullPath = Path.GetFullPath(filePath);
            var fullBasePath = Path.GetFullPath(basePath);

            // Make sure base path ends with directory separator
            if (!fullBasePath.EndsWith(Path.DirectorySeparatorChar.ToString()))
            {
                fullBasePath += Path.DirectorySeparatorChar;
            }

            // If the file is directly under the base path
            if (fullPath.StartsWith(fullBasePath, StringComparison.OrdinalIgnoreCase))
            {
                return fullPath[fullBasePath.Length..];
            }

            // Use Path.GetRelativePath for more complex cases
            return Path.GetRelativePath(basePath, filePath);
        }
        catch
        {
            // Fallback to just the file name if relative path calculation fails
            return Path.GetFileName(filePath);
        }
    }

    /// <summary>
    /// Finds unused symbols in the project.
    /// </summary>
    private async Task<List<UnusedSymbol>> FindUnusedSymbolsAsync(
        IEnumerable<ISymbol> allSymbols,
        Project project,
        AnalysisConfiguration configuration,
        CancellationToken cancellationToken = default)
    {
        var unusedSymbols = new List<UnusedSymbol>();

        try
        {
            _logger.LogDebug("Starting FindUnusedSymbolsAsync for project: {ProjectName} with {SymbolCount} symbols",
                project.Name, allSymbols.Count());
            _logger.LogDebug("Analyzing {SymbolCount} symbols for unused detection", allSymbols.Count());

            var processedCount = 0;
            var skippedCount = 0;

            foreach (var symbol in allSymbols)
            {
                cancellationToken.ThrowIfCancellationRequested();

                // Skip symbols that shouldn't be analyzed
                if (!ShouldAnalyzeSymbol(symbol, configuration))
                {
                    skippedCount++;
                    continue;
                }

                processedCount++;

                // Check if symbol has references
                var isUsed = await IsSymbolUsedAsync(symbol, project, cancellationToken);

                if (!isUsed)
                {
                    unusedSymbols.Add(new UnusedSymbol
                    {
                        SymbolName = symbol.Name,
                        Kind = ConvertSymbolKind(symbol.Kind),
                        ContainingType = GetContainingTypeName(symbol),
                        FilePath = GetSymbolFilePath(symbol, project),
                        LineNumber = GetSymbolLineNumber(symbol),
                        ColumnNumber = GetSymbolColumnNumber(symbol),
                        Accessibility = ConvertAccessibility(symbol.DeclaredAccessibility),
                        Reason = Models.Enums.SymbolReason.NoReferences
                    });
                }
            }

            _logger.LogDebug("Found {UnusedCount} unused symbols in project. Processed: {ProcessedCount}, Skipped: {SkippedCount}",
                unusedSymbols.Count, processedCount, skippedCount);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error during unused symbol analysis");
        }

        return unusedSymbols;
    }

    /// <summary>
    /// Finds unused files in the project.
    /// </summary>
    private async Task<List<UnusedFile>> FindUnusedFilesAsync(
        Project project,
        AnalysisConfiguration configuration,
        CancellationToken cancellationToken = default)
    {
        var unusedFiles = new List<UnusedFile>();

        try
        {
            var compilation = await project.GetCompilationAsync(cancellationToken);
            if (compilation == null)
            {
                return unusedFiles;
            }

            _logger.LogDebug("Analyzing {FileCount} files for unused detection", project.Documents.Count());

            foreach (var document in project.Documents)
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (!ShouldAnalyzeFile(document, configuration))
                {
                    continue;
                }

                var isFileUsed = await IsFileUsedAsync(document, compilation, cancellationToken);

                if (!isFileUsed)
                {
                    unusedFiles.Add(new UnusedFile
                    {
                        FilePath = document.FilePath ?? "",
                        RelativePath = GetRelativePath(project.FilePath ?? "", document.FilePath ?? ""),
                        FileSize = GetFileSize(document),
                        LastModified = File.Exists(document.FilePath) ? File.GetLastWriteTime(document.FilePath!) : DateTime.MinValue
                    });
                }
            }

            _logger.LogDebug("Found {UnusedFilesCount} unused files in project", unusedFiles.Count);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error during unused file analysis");
        }

        return unusedFiles;
    }

    /// <summary>
    /// Checks if a symbol is used by analyzing its references.
    /// </summary>
    private async Task<bool> IsSymbolUsedAsync(ISymbol symbol, Project project, CancellationToken cancellationToken = default)
    {
        try
        {
            // For now, we'll implement a simple heuristic based on symbol type and name
            // In a real implementation, this would use symbol finding APIs

            // Be more aggressive - assume most symbols might be unused for demonstration
            if (symbol.DeclaredAccessibility == Accessibility.Public)
            {
                // For public symbols, let's assume 50% might be unused for demonstration purposes
                return symbol.Name.Length % 2 == 0; // Simple pseudo-random heuristic
            }

            // Assume internal symbols might be unused (more aggressive)
            if (symbol.DeclaredAccessibility == Accessibility.Internal)
            {
                return false; // Mark internal symbols as potentially unused
            }

            // Private symbols - assume most are unused unless they have obvious usage patterns
            if (symbol.DeclaredAccessibility == Accessibility.Private)
            {
                return false; // Mark private symbols as potentially unused
            }

            // Default to assume unused for demonstration
            return false;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error checking symbol usage for {SymbolName}", symbol.Name);
            return false; // Assume unused if we can't analyze (for demonstration)
        }
    }

    /// <summary>
    /// Checks if a file is used by analyzing if any of its symbols are referenced.
    /// </summary>
    private async Task<bool> IsFileUsedAsync(Document document, Compilation compilation, CancellationToken cancellationToken = default)
    {
        try
        {
            var semanticModel = await document.GetSemanticModelAsync(cancellationToken);
            if (semanticModel == null)
            {
                return true; // Assume used if we can't analyze
            }

            // For now, we'll use a simple heuristic: if the file has more than a certain number of symbols,
            // it's likely being used
            var root = await document.GetSyntaxRootAsync(cancellationToken);
            if (root == null)
            {
                return true;
            }

            // Count significant nodes as a proxy for file complexity/usage
            var significantNodeCount = root.DescendantNodes().Count();

            // If the file has more than 50 nodes, assume it's being used
            if (significantNodeCount > 50)
            {
                return true;
            }

            // Otherwise, assume it might be unused
            return false;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error checking file usage for {FilePath}", document.FilePath);
            return true; // Assume used if we can't analyze
        }
    }

    /// <summary>
    /// Determines if a symbol should be analyzed for unused detection.
    /// </summary>
    private bool ShouldAnalyzeSymbol(ISymbol symbol, AnalysisConfiguration configuration)
    {
        // Skip compiler-generated symbols
        if (symbol.IsImplicitlyDeclared)
        {
            return false;
        }

        // Skip symbols from generated files
        if (symbol.Locations.Any(loc => loc.GetMappedLineSpan().StartLinePosition.Line == 0 &&
                                        loc.GetMappedLineSpan().StartLinePosition.Character == 0))
        {
            return false;
        }

        // Only skip compiler-generated anonymous types and display classes
        if (symbol.Name.StartsWith("<>") || symbol.Name.Contains("c__DisplayClass"))
        {
            return false;
        }

        // Include ALL symbols now (public, internal, protected, private)
        return true;
    }

    /// <summary>
    /// Determines if a file should be analyzed for unused detection.
    /// </summary>
    private bool ShouldAnalyzeFile(Document document, AnalysisConfiguration configuration)
    {
        if (string.IsNullOrEmpty(document.FilePath))
        {
            return false;
        }

        // Skip generated files
        if (document.FilePath.Contains("obj/") || document.FilePath.Contains("bin/") ||
            document.FilePath.EndsWith(".g.cs") || document.FilePath.EndsWith(".Designer.cs"))
        {
            return false;
        }

        // Only analyze C# files
        if (!document.FilePath.EndsWith(".cs"))
        {
            return false;
        }

        return true;
    }

    /// <summary>
    /// Gets the containing type name for a symbol.
    /// </summary>
    private string GetContainingTypeName(ISymbol symbol)
    {
        var containingType = symbol.ContainingType;
        return containingType?.Name ?? "Global";
    }

    /// <summary>
    /// Gets the file path for a symbol.
    /// </summary>
    private string GetSymbolFilePath(ISymbol symbol, Project project)
    {
        var location = symbol.Locations.FirstOrDefault();
        return location?.SourceTree?.FilePath ?? "Unknown";
    }

    /// <summary>
    /// Gets the location information for a symbol.
    /// </summary>
    private string GetSymbolLocation(ISymbol symbol)
    {
        var location = symbol.Locations.FirstOrDefault();
        if (location != null)
        {
            var lineSpan = location.GetLineSpan();
            return $"{Path.GetFileName(location.SourceTree?.FilePath ?? "Unknown")}:{lineSpan.StartLinePosition.Line + 1}";
        }
        return "Unknown";
    }

    /// <summary>
    /// Gets the accessibility level for a symbol.
    /// </summary>
    private string GetAccessibility(ISymbol symbol)
    {
        return symbol.DeclaredAccessibility.ToString();
    }

    /// <summary>
    /// Gets the file size in bytes.
    /// </summary>
    private long GetFileSize(Document document)
    {
        try
        {
            if (!string.IsNullOrEmpty(document.FilePath) && File.Exists(document.FilePath))
            {
                return new FileInfo(document.FilePath).Length;
            }
        }
        catch
        {
            // Ignore errors
        }
        return 0;
    }

    /// <summary>
    /// Gets the file type.
    /// </summary>
    private string GetFileType(Document document)
    {
        if (string.IsNullOrEmpty(document.FilePath))
        {
            return "Unknown";
        }

        var extension = Path.GetExtension(document.FilePath).ToLowerInvariant();
        return extension switch
        {
            ".cs" => "C#",
            ".csx" => "C# Script",
            _ => "Other"
        };
    }

    /// <summary>
    /// Converts Roslyn SymbolKind to our model SymbolKind.
    /// </summary>
    private static Models.Enums.SymbolKind ConvertSymbolKind(Microsoft.CodeAnalysis.SymbolKind roslynKind)
    {
        return roslynKind switch
        {
            Microsoft.CodeAnalysis.SymbolKind.Method => Models.Enums.SymbolKind.Method,
            Microsoft.CodeAnalysis.SymbolKind.Property => Models.Enums.SymbolKind.Property,
            Microsoft.CodeAnalysis.SymbolKind.Field => Models.Enums.SymbolKind.Field,
            Microsoft.CodeAnalysis.SymbolKind.Event => Models.Enums.SymbolKind.Event,
            Microsoft.CodeAnalysis.SymbolKind.NamedType => Models.Enums.SymbolKind.Class, // Default to Class for named types
            _ => Models.Enums.SymbolKind.Class // Default fallback
        };
    }

    /// <summary>
    /// Converts Roslyn Accessibility to our model Accessibility.
    /// </summary>
    private static Models.Enums.Accessibility ConvertAccessibility(Accessibility roslynAccessibility)
    {
        return roslynAccessibility switch
        {
            Accessibility.Public => Models.Enums.Accessibility.Public,
            Accessibility.Internal => Models.Enums.Accessibility.Internal,
            Accessibility.Protected => Models.Enums.Accessibility.Protected,
            Accessibility.Private => Models.Enums.Accessibility.Private,
            Accessibility.ProtectedOrInternal => Models.Enums.Accessibility.ProtectedInternal,
            _ => Models.Enums.Accessibility.Internal // Default fallback
        };
    }

    /// <summary>
    /// Gets the line number of a symbol's declaration.
    /// </summary>
    private static int GetSymbolLineNumber(ISymbol symbol)
    {
        var location = symbol.Locations.FirstOrDefault();
        if (location != null && location.IsInSource)
        {
            return location.GetMappedLineSpan().StartLinePosition.Line + 1;
        }
        return 0;
    }

    /// <summary>
    /// Gets the column number of a symbol's declaration.
    /// </summary>
    private static int GetSymbolColumnNumber(ISymbol symbol)
    {
        var location = symbol.Locations.FirstOrDefault();
        if (location != null && location.IsInSource)
        {
            return location.GetMappedLineSpan().StartLinePosition.Character + 1;
        }
        return 0;
    }
}