using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.Extensions.Logging;
using System.Text.RegularExpressions;
using UnusedCodeAnalyzer.Core.Interfaces;
using UnusedCodeAnalyzer.Core.Models.Analysis;
using UnusedCodeAnalyzer.Core.Models.Configuration;
using UnusedCodeAnalyzer.Core.Models.Enums;

// Alias directives to resolve ambiguity
using CustomSymbolKind = UnusedCodeAnalyzer.Core.Models.Enums.SymbolKind;
using CustomAccessibility = UnusedCodeAnalyzer.Core.Models.Enums.Accessibility;

namespace UnusedCodeAnalyzer.Core.Services.Analysis;

/// <summary>
/// Service for analyzing source files for unused code.
/// </summary>
public class FileAnalyzer : IFileAnalyzer
{
    private readonly ILogger<FileAnalyzer> _logger;
    private readonly ISymbolAnalyzer _symbolAnalyzer;
    private readonly IBatchProcessor _batchProcessor;
    private readonly ISemanticAnalyzer _semanticAnalyzer;

    /// <summary>
    /// Initializes a new instance of the <see cref="FileAnalyzer"/> class.
    /// </summary>
    /// <param name="logger">The logger.</param>
    /// <param name="symbolAnalyzer">The symbol analyzer service.</param>
    /// <param name="batchProcessor">The batch processor for performance optimization.</param>
    /// <param name="semanticAnalyzer">The semantic analyzer service.</param>
    public FileAnalyzer(
        ILogger<FileAnalyzer> logger,
        ISymbolAnalyzer symbolAnalyzer,
        IBatchProcessor batchProcessor,
        ISemanticAnalyzer semanticAnalyzer)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _symbolAnalyzer = symbolAnalyzer ?? throw new ArgumentNullException(nameof(symbolAnalyzer));
        _batchProcessor = batchProcessor ?? throw new ArgumentNullException(nameof(batchProcessor));
        _semanticAnalyzer = semanticAnalyzer ?? throw new ArgumentNullException(nameof(semanticAnalyzer));
    }

    /// <summary>
    /// Analyzes a source file for unused symbols.
    /// </summary>
    /// <param name="filePath">Path to the source file.</param>
    /// <param name="project">Containing project.</param>
    /// <param name="configuration">Analysis configuration.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>File analysis results.</returns>
    public async Task<SourceFileAnalysis> AnalyzeFileAsync(
        Document document,
        ProjectAnalysis projectAnalysis,
        AnalysisConfiguration configuration,
        CancellationToken cancellationToken = default)
    {
        if (document == null)
        {
            throw new ArgumentNullException(nameof(document));
        }

        if (projectAnalysis == null)
        {
            throw new ArgumentNullException(nameof(projectAnalysis));
        }

        if (configuration == null)
        {
            throw new ArgumentNullException(nameof(configuration));
        }

        try
        {
            _logger.LogDebug("Analyzing file: {FilePath}", filePath);

            var analysis = new SourceFileAnalysis
            {
                FilePath = filePath,
                RelativePath = GetRelativePath(filePath, project.Directory?.Path ?? ""),
                Status = FileAnalysisStatus.Analyzed
            };

            // Get the document for this file
            var document = project.GetDocument(filePath);
            if (document == null)
            {
                _logger.LogWarning("Could not find document for file: {FilePath}", filePath);
                analysis.Status = FileAnalysisStatus.Error;
                analysis.Exclusions.Add("File not found in project");
                return analysis;
            }

            // Get syntax tree and semantic model
            var syntaxTree = await document.GetSyntaxTreeAsync(cancellationToken);
            if (syntaxTree == null)
            {
                _logger.LogWarning("Could not get syntax tree for file: {FilePath}", filePath);
                analysis.Status = FileAnalysisStatus.Error;
                analysis.Exclusions.Add("Unable to parse syntax tree");
                return analysis;
            }

            var semanticModel = await document.GetSemanticModelAsync(cancellationToken);
            if (semanticModel == null)
            {
                _logger.LogWarning("Could not get semantic model for file: {FilePath}", filePath);
                analysis.Status = FileAnalysisStatus.Error;
                analysis.Exclusions.Add("Unable to create semantic model");
                return analysis;
            }

            // Get compilation for symbol analysis
            var compilation = await project.GetCompilationAsync(cancellationToken);
            if (compilation == null)
            {
                _logger.LogWarning("Could not get compilation for project: {ProjectName}", projectAnalysis.ProjectName);
                analysis.Status = FileAnalysisStatus.Error;
                analysis.Exclusions.Add("Unable to create compilation");
                return analysis;
            }

            // Check if file should be excluded
            var exclusionReasons = await GetExclusionReasonsAsync(filePath, document, configuration);
            if (exclusionReasons.Any())
            {
                analysis.Status = FileAnalysisStatus.Excluded;
                analysis.Exclusions.AddRange(exclusionReasons);
                return analysis;
            }

            // Extract symbols from the file
            var symbols = await ExtractSymbolsFromFileAsync(syntaxTree, semanticModel, cancellationToken);
            analysis.TotalSymbols = symbols.Count;

            if (!symbols.Any())
            {
                _logger.LogDebug("No symbols found in file: {FilePath}", filePath);
                analysis.Status = FileAnalysisStatus.NoSymbols;
                return analysis;
            }

            // Analyze symbols for usage using batch processing
            var unusedSymbols = await AnalyzeSymbolsUsageAsync(symbols, compilation, configuration, cancellationToken);
            analysis.UnusedSymbolsList = unusedSymbols.ToList();
            analysis.UnusedSymbols = unusedSymbols.Count;
            analysis.UsedSymbols = analysis.TotalSymbols - analysis.UnusedSymbols;

            // Determine if file is completely unused
            analysis.IsCompletelyUnused = IsFileCompletelyUnused(filePath, analysis.UnusedSymbolsList);

            // Validate the analysis results
            var validationErrors = analysis.Validate();
            if (validationErrors.Any())
            {
                _logger.LogWarning("Analysis validation failed for file {FilePath}: {Errors}",
                    filePath, string.Join(", ", validationErrors));
                analysis.Status = FileAnalysisStatus.Error;
                analysis.Exclusions.AddRange(validationErrors);
            }

            _logger.LogDebug(
                "File analysis completed for {FilePath}: Total={Total}, Unused={Unused}, Status={Status}",
                filePath, analysis.TotalSymbols, analysis.UnusedSymbols, analysis.Status);

            return analysis;
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("File analysis was cancelled for: {FilePath}", filePath);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error analyzing file: {FilePath}", filePath);

            var errorAnalysis = new SourceFileAnalysis
            {
                FilePath = filePath,
                RelativePath = GetRelativePath(filePath, project.Directory?.Path ?? ""),
                Status = FileAnalysisStatus.Error
            };
            errorAnalysis.Exclusions.Add($"Analysis error: {ex.Message}");

            return errorAnalysis;
        }
    }

    /// <summary>
    /// Determines if a file is completely unused.
    /// </summary>
    /// <param name="filePath">Path to the source file.</param>
    /// <param name="unusedSymbols">List of unused symbols in the file.</param>
    /// <returns>True if the file is completely unused.</returns>
    public bool IsFileCompletelyUnused(string filePath, IEnumerable<UnusedSymbol> unusedSymbols)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            return false;
        }

        var unusedSymbolsList = unusedSymbols?.ToList() ?? new List<UnusedSymbol>();

        // If there are no unused symbols, the file can't be completely unused
        if (!unusedSymbolsList.Any())
        {
            return false;
        }

        try
        {
            // Read the file to check for non-symbol content
            var fileContent = File.ReadAllText(filePath);
            var lines = fileContent.Split('\n', StringSplitOptions.RemoveEmptyEntries);

            // Count lines with actual code (excluding empty lines, comments, and using statements)
            var codeLines = lines.Count(line =>
                !string.IsNullOrWhiteSpace(line) &&
                !line.TrimStart().StartsWith("//") &&
                !line.TrimStart().StartsWith("/*") &&
                !line.TrimStart().StartsWith("*") &&
                !line.TrimStart().StartsWith("using ") &&
                !line.TrimStart().StartsWith("namespace ") &&
                !line.TrimStart().StartsWith("{") &&
                !line.TrimStart().StartsWith("}"));

            // If file has very few code lines and all symbols are unused, consider it completely unused
            if (codeLines <= 5 && unusedSymbolsList.Any())
            {
                return true;
            }

            // Check if all significant symbols are unused
            var significantSymbols = unusedSymbolsList.Where(s =>
                s.Kind != CustomSymbolKind.Field &&  // Fields might be backing fields for properties
                s.Kind != CustomSymbolKind.Constructor && // Constructors are often required
                s.CustomAccessibility != CustomAccessibility.Private); // Private symbols are less critical

            // If all significant symbols are unused and the file is small, consider it completely unused
            return significantSymbols.Count() > 0 &&
                   codeLines <= 20 &&
                   significantSymbols.Count() >= unusedSymbolsList.Count() * 0.8;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error determining if file is completely unused: {FilePath}", filePath);
            return false;
        }
    }

    /// <summary>
    /// Estimates lines of code in a file.
    /// </summary>
    /// <param name="filePath">Path to the source file.</param>
    /// <returns>Estimated lines of code.</returns>
    public async Task<int> EstimateLinesOfCodeAsync(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
        {
            return 0;
        }

        try
        {
            _logger.LogDebug("Estimating lines of code for: {FilePath}", filePath);

            var content = await File.ReadAllTextAsync(filePath);
            var lines = content.Split('\n', StringSplitOptions.None);

            var codeLines = 0;
            var inMultiLineComment = false;

            foreach (var line in lines)
            {
                var trimmedLine = line.Trim();

                // Skip empty lines
                if (string.IsNullOrEmpty(trimmedLine))
                {
                    continue;
                }

                // Handle multi-line comments
                if (trimmedLine.StartsWith("/*"))
                {
                    inMultiLineComment = true;
                }

                if (inMultiLineComment)
                {
                    if (trimmedLine.EndsWith("*/"))
                    {
                        inMultiLineComment = false;
                    }
                    continue;
                }

                // Skip single-line comments
                if (trimmedLine.StartsWith("//"))
                {
                    continue;
                }

                // Skip using statements and namespace declarations (they don't count as LOC)
                if (trimmedLine.StartsWith("using ") ||
                    trimmedLine.StartsWith("namespace ") ||
                    trimmedLine == "{" ||
                    trimmedLine == "}")
                {
                    continue;
                }

                // Count as line of code
                codeLines++;
            }

            _logger.LogDebug("Estimated {CodeLines} lines of code for file: {FilePath}", codeLines, filePath);
            return codeLines;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error estimating lines of code for file: {FilePath}", filePath);
            return 0;
        }
    }

    /// <summary>
    /// Gets the relative path from project root.
    /// </summary>
    /// <param name="filePath">The absolute file path.</param>
    /// <param name="projectPath">The project directory path.</param>
    /// <returns>Relative path.</returns>
    private static string GetRelativePath(string filePath, string projectPath)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(projectPath))
            {
                return Path.GetFileName(filePath);
            }

            var fullPath = Path.GetFullPath(filePath);
            var fullProjectPath = Path.GetFullPath(projectPath);

            if (fullPath.StartsWith(fullProjectPath, StringComparison.OrdinalIgnoreCase))
            {
                return fullPath[fullProjectPath.Length..].TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            }

            return Path.GetFileName(filePath);
        }
        catch
        {
            return Path.GetFileName(filePath);
        }
    }

    /// <summary>
    /// Gets exclusion reasons for a file.
    /// </summary>
    /// <param name="filePath">The file path.</param>
    /// <param name="document">The document.</param>
    /// <param name="configuration">The analysis configuration.</param>
    /// <returns>List of exclusion reasons.</returns>
    private async Task<List<string>> GetExclusionReasonsAsync(
        string filePath,
        Document document,
        AnalysisConfiguration configuration)
    {
        var reasons = new List<string>();

        try
        {
            // Check file size
            var fileInfo = new FileInfo(filePath);
            if (fileInfo.Length > configuration.Options.MaxFileSizeBytes)
            {
                reasons.Add($"File too large: {fileInfo.Length:N0} bytes");
            }

            // Check if file is generated
            if (IsGeneratedFile(filePath))
            {
                if (configuration.Options.ExcludeGeneratedCode)
                {
                    reasons.Add("Generated code file");
                }
                else if (!configuration.Options.AnalyzeGeneratedCode)
                {
                    reasons.Add("Generated code analysis disabled");
                }
            }

            // Check if file is in test project
            if (IsTestProject(document.Project.Name))
            {
                if (!configuration.Options.IncludeTests)
                {
                    reasons.Add("Test project file");
                }
            }

            // Check ignore patterns
            var relativePath = GetRelativePath(filePath, document.Project.Directory?.Path ?? "");
            if (configuration.IgnoreRules.FilePatterns.Any(p => ShouldIgnoreFile(relativePath, p)))
            {
                reasons.Add("Matches ignore pattern");
            }

            // Check lines of code limit
            var loc = await EstimateLinesOfCodeAsync(filePath);
            if (loc > configuration.Options.MaxLinesPerFile)
            {
                reasons.Add($"Too many lines: {loc:N0} lines");
            }

            // Check file category
            var category = GetFileCategory(filePath, document.Project.Name);
            if (category == FileCategory.Configuration && !configuration.Options.AnalyzeConfigFiles)
            {
                reasons.Add("Configuration file");
            }

            if (category == FileCategory.Documentation && !configuration.Options.AnalyzeDocumentationFiles)
            {
                reasons.Add("Documentation file");
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error checking exclusion reasons for file: {FilePath}", filePath);
            reasons.Add($"Error checking exclusions: {ex.Message}");
        }

        return reasons;
    }

    /// <summary>
    /// Extracts symbols from a syntax tree.
    /// </summary>
    /// <param name="syntaxTree">The syntax tree.</param>
    /// <param name="semanticModel">The semantic model.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>List of symbols in the file.</returns>
    private async Task<List<ISymbol>> ExtractSymbolsFromFileAsync(
        SyntaxTree syntaxTree,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        var symbols = new List<ISymbol>();

        try
        {
            var root = await syntaxTree.GetRootAsync(cancellationToken);

            // Find all symbol declarations
            var symbolDeclarations = root.DescendantNodes()
                .Where(node => node.IsKind(SyntaxKind.ClassDeclaration) ||
                              node.IsKind(SyntaxKind.InterfaceDeclaration) ||
                              node.IsKind(SyntaxKind.StructDeclaration) ||
                              node.IsKind(SyntaxKind.EnumDeclaration) ||
                              node.IsKind(SyntaxKind.MethodDeclaration) ||
                              node.IsKind(SyntaxKind.PropertyDeclaration) ||
                              node.IsKind(SyntaxKind.FieldDeclaration) ||
                              node.IsKind(SyntaxKind.EventDeclaration) ||
                              node.IsKind(SyntaxKind.DelegateDeclaration));

            foreach (var declaration in symbolDeclarations)
            {
                var symbol = semanticModel.GetDeclaredSymbol(declaration);
                if (symbol != null && ShouldIncludeSymbol(symbol))
                {
                    symbols.Add(symbol);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error extracting symbols from syntax tree");
        }

        return symbols;
    }

    /// <summary>
    /// Analyzes symbols for usage using batch processing.
    /// </summary>
    /// <param name="symbols">List of symbols to analyze.</param>
    /// <param name="compilation">Compilation context.</param>
    /// <param name="configuration">Analysis configuration.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>List of unused symbols.</returns>
    private async Task<IEnumerable<UnusedSymbol>> AnalyzeSymbolsUsageAsync(
        List<ISymbol> symbols,
        Compilation compilation,
        AnalysisConfiguration configuration,
        CancellationToken cancellationToken)
    {
        if (!symbols.Any())
        {
            return Enumerable.Empty<UnusedSymbol>();
        }

        try
        {
            _logger.LogDebug("Analyzing usage for {SymbolCount} symbols using batch processing", symbols.Count);

            // Calculate optimal batch size
            var batchSize = _batchProcessor.CalculateOptimalBatchSize(
                symbols.Count,
                estimatedItemSize: 1024, // Estimated size per symbol
                memoryLimitMb: configuration.Performance.MaxMemoryUsageMb);

            // Process symbols in batches
            var unusedSymbols = new List<UnusedSymbol>();

            var batchResults = await _batchProcessor.ProcessInBatchesAsync(
                symbols,
                async symbol => await AnalyzeSingleSymbolAsync(symbol, compilation, configuration, cancellationToken),
                batchSize,
                cancellationToken);

            foreach (var result in batchResults)
            {
                if (result != null)
                {
                    unusedSymbols.Add(result);
                }
            }

            _logger.LogDebug("Found {UnusedCount} unused symbols out of {TotalCount} analyzed",
                unusedSymbols.Count, symbols.Count);

            return unusedSymbols;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during batch symbol usage analysis");
            return Enumerable.Empty<UnusedSymbol>();
        }
    }

    /// <summary>
    /// Analyzes a single symbol for usage.
    /// </summary>
    /// <param name="symbol">The symbol to analyze.</param>
    /// <param name="compilation">Compilation context.</param>
    /// <param name="configuration">Analysis configuration.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Unused symbol if unused, null otherwise.</returns>
    private async Task<UnusedSymbol?> AnalyzeSingleSymbolAsync(
        ISymbol symbol,
        Compilation compilation,
        AnalysisConfiguration configuration,
        CancellationToken cancellationToken)
    {
        try
        {
            // Check if symbol should be analyzed based on configuration
            if (!_symbolAnalyzer.ShouldAnalyzeSymbol(symbol, configuration))
            {
                return null;
            }

            // Analyze symbol usage
            var usageResult = await _symbolAnalyzer.AnalyzeSymbolUsageAsync(symbol, compilation, cancellationToken);

            if (usageResult.IsUsed)
            {
                return null; // Symbol is used, not unused
            }

            // Get symbol location
            var location = await _symbolAnalyzer.GetSymbolLocationAsync(symbol, cancellationToken);

            // Create unused symbol result
            var unusedSymbol = new UnusedSymbol
            {
                SymbolName = symbol.Name,
                FullyQualifiedName = symbol.ToDisplayString(),
                Kind = ConvertSymbolKind(symbol.Kind),
                CustomAccessibility = ConvertAccessibility(symbol.DeclaredAccessibility),
                ContainingType = symbol.ContainingType?.ToDisplayString() ?? "",
                FilePath = location.FilePath,
                LineNumber = location.LineNumber,
                ColumnNumber = location.ColumnNumber,
                Reason = usageResult.Reason,
                Confidence = usageResult.Confidence,
                Attributes = symbol.GetAttributes().Select(a => a.AttributeClass?.Name ?? "").Where(n => !string.IsNullOrEmpty(n)).ToList()
            };

            return unusedSymbol;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error analyzing symbol: {SymbolName}", symbol.Name);
            return null;
        }
    }

    /// <summary>
    /// Determines if a symbol should be included in analysis.
    /// </summary>
    /// <param name="symbol">The symbol to check.</param>
    /// <returns>True if the symbol should be included.</returns>
    private static bool ShouldIncludeSymbol(ISymbol symbol)
    {
        // Skip compiler-generated symbols
        if (symbol.IsImplicitlyDeclared)
        {
            return false;
        }

        // Skip symbols from external assemblies
        if (!symbol.Locations.Any(loc => loc.IsInSource))
        {
            return false;
        }

        // Skip certain symbol kinds that are not typically relevant
        return symbol.Kind != CustomSymbolKind.Parameter &&
               symbol.Kind != CustomSymbolKind.TypeParameter &&
               symbol.Kind != CustomSymbolKind.Assembly &&
               symbol.Kind != CustomSymbolKind.Module &&
               symbol.Kind != CustomSymbolKind.Namespace &&
               symbol.Kind != CustomSymbolKind.Preprocessing;
    }

    /// <summary>
    /// Converts Roslyn CustomSymbolKind to our CustomSymbolKind enum.
    /// </summary>
    /// <param name="roslynKind">The Roslyn CustomSymbolKind.</param>
    /// <returns>Our CustomSymbolKind enum value.</returns>
    private static CustomSymbolKind ConvertSymbolKind(Microsoft.CodeAnalysis.SymbolKind roslynKind)
    {
        return roslynKind switch
        {
            Microsoft.CodeAnalysis.SymbolKind.NamedType => CustomSymbolKind.Class,
            Microsoft.CodeAnalysis.SymbolKind.Method => CustomSymbolKind.Method,
            Microsoft.CodeAnalysis.SymbolKind.Property => CustomSymbolKind.Property,
            Microsoft.CodeAnalysis.SymbolKind.Field => CustomSymbolKind.Field,
            Microsoft.CodeAnalysis.SymbolKind.Event => CustomSymbolKind.Event,
            Microsoft.CodeAnalysis.SymbolKind.Constructor => CustomSymbolKind.Constructor,
            Microsoft.CodeAnalysis.SymbolKind.Delegate => CustomSymbolKind.Delegate,
            Microsoft.CodeAnalysis.SymbolKind.Interface => CustomSymbolKind.Interface,
            Microsoft.CodeAnalysis.SymbolKind.Struct => CustomSymbolKind.Struct,
            Microsoft.CodeAnalysis.SymbolKind.Enum => CustomSymbolKind.Enum,
            _ => CustomSymbolKind.Unknown
        };
    }

    /// <summary>
    /// Converts Roslyn CustomAccessibility to our CustomAccessibility enum.
    /// </summary>
    /// <param name="roslynAccessibility">The Roslyn CustomAccessibility.</param>
    /// <returns>Our CustomAccessibility enum value.</returns>
    private static CustomAccessibility ConvertAccessibility(Microsoft.CodeAnalysis.Accessibility roslynAccessibility)
    {
        return roslynAccessibility switch
        {
            microsoft.CodeAnalysis.Accessibility.Public => CustomAccessibility.Public,
            microsoft.CodeAnalysis.Accessibility.Internal => CustomAccessibility.Internal,
            microsoft.CodeAnalysis.Accessibility.Protected => CustomAccessibility.Protected,
            microsoft.CodeAnalysis.Accessibility.Private => CustomAccessibility.Private,
            microsoft.CodeAnalysis.Accessibility.ProtectedOrInternal => CustomAccessibility.ProtectedInternal,
            microsoft.CodeAnalysis.Accessibility.ProtectedAndInternal => CustomAccessibility.Private,
            _ => CustomAccessibility.Unknown
        };
    }

    /// <summary>
    /// Checks if a file is a generated file.
    /// </summary>
    /// <param name="filePath">The file path.</param>
    /// <returns>True if the file is generated.</returns>
    private static bool IsGeneratedFile(string filePath)
    {
        var fileName = Path.GetFileName(filePath);
        var directory = Path.GetDirectoryName(filePath) ?? "";

        return fileName.EndsWith(".g.cs", StringComparison.OrdinalIgnoreCase) ||
               fileName.EndsWith(".generated.cs", StringComparison.OrdinalIgnoreCase) ||
               fileName.EndsWith(".designer.cs", StringComparison.OrdinalIgnoreCase) ||
               fileName.Contains("Generated", StringComparison.OrdinalIgnoreCase) ||
               directory.Contains("Generated", StringComparison.OrdinalIgnoreCase) ||
               directory.Contains("obj", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Checks if a project is a test project.
    /// </summary>
    /// <param name="projectName">The project name.</param>
    /// <returns>True if it's a test project.</returns>
    private static bool IsTestProject(string projectName)
    {
        return projectName.Contains("Test", StringComparison.OrdinalIgnoreCase) ||
               projectName.Contains("Tests", StringComparison.OrdinalIgnoreCase) ||
               projectName.EndsWith(".Tests", StringComparison.OrdinalIgnoreCase) ||
               projectName.EndsWith(".Test", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Checks if a file should be ignored based on pattern.
    /// </summary>
    /// <param name="filePath">The file path.</param>
    /// <param name="pattern">The pattern to match.</param>
    /// <returns>True if the file should be ignored.</returns>
    private static bool ShouldIgnoreFile(string filePath, FilePattern pattern)
    {
        try
        {
            if (pattern.PatternType == PatternType.Wildcard)
            {
                return WildcardMatches(filePath, pattern.Value);
            }
            else if (pattern.PatternType == PatternType.Regex)
            {
                return Regex.IsMatch(filePath, pattern.Value, RegexOptions.IgnoreCase);
            }
        }
        catch
        {
            // If pattern matching fails, don't ignore the file
        }

        return false;
    }

    /// <summary>
    /// Checks if a file path matches a wildcard pattern.
    /// </summary>
    /// <param name="filePath">The file path.</param>
    /// <param name="pattern">The wildcard pattern.</param>
    /// <returns>True if the file matches the pattern.</returns>
    private static bool WildcardMatches(string filePath, string pattern)
    {
        try
        {
            var regexPattern = Regex.Escape(pattern)
                .Replace("\\*", ".*")
                .Replace("\\?", ".");

            return Regex.IsMatch(filePath, $"^{regexPattern}$", RegexOptions.IgnoreCase);
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Gets the category of a file.
    /// </summary>
    /// <param name="filePath">The file path.</param>
    /// <param name="projectName">The project name.</param>
    /// <returns>The file category.</returns>
    private static FileCategory GetFileCategory(string filePath, string projectName)
    {
        var fileName = Path.GetFileName(filePath);
        var extension = Path.GetExtension(filePath);

        // Check if it's a test file
        if (IsTestProject(projectName))
        {
            return FileCategory.Test;
        }

        // Check if it's generated
        if (IsGeneratedFile(filePath))
        {
            return FileCategory.Generated;
        }

        // Check file extensions and names for categorization
        if (extension == ".md" || extension == ".txt" || extension == ".rst")
        {
            return FileCategory.Documentation;
        }

        if (extension == ".json" || extension == ".xml" || extension == ".config" ||
            extension == ".yml" || extension == ".yaml" || extension == ".csproj" ||
            extension == ".sln")
        {
            return FileCategory.Configuration;
        }

        if (extension == ".cs")
        {
            return FileCategory.Code;
        }

        // Default to external for unknown types
        return FileCategory.External;
    }

    /// <summary>
    /// Determines if a file should be completely removed (unused).
    /// </summary>
    /// <param name="document">The document to analyze.</param>
    /// <param name="fileAnalysis">The analysis results for the file.</param>
    /// <param name="configuration">The analysis configuration.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the analysis operation and contains the unused file information if applicable.</returns>
    public async Task<UnusedFile?> DetermineIfUnusedFileAsync(
        Document document,
        SourceFileAnalysis fileAnalysis,
        AnalysisConfiguration configuration,
        CancellationToken cancellationToken = default)
    {
        if (fileAnalysis.IsCompletelyUnused && !fileAnalysis.Exclusions.Any())
        {
            var fileInfo = new FileInfo(filePath);

            return new UnusedFile
            {
                FilePath = filePath,
                RelativePath = Path.GetRelativePath(filePath, Directory.GetCurrentDirectory()),
                LastModified = fileInfo.LastWriteTime,
                FileSize = fileInfo.Length,
                EstimatedLinesOfCode = await EstimateLinesOfCodeAsync(filePath, cancellationToken),
                Category = GetFileCategory(filePath, document.Project.Name),
                ExclusionReason = ExclusionReason.NotExcluded,
                PotentialReferences = new List<string>()
            };
        }

        return null;
    }

    /// <summary>
    /// Determines if a file should be excluded from analysis.
    /// </summary>
    /// <param name="document">The document to check.</param>
    /// <param name="configuration">The analysis configuration.</param>
    /// <returns>True if the file should be excluded, along with the exclusion reason.</returns>
    public (bool ShouldExclude, ExclusionReason Reason) ShouldExcludeFile(Document document, AnalysisConfiguration configuration)
    {
        // Check ignore patterns
        foreach (var pattern in configuration.IgnoreRules.FilePatterns.Where(p => !p.Include))
        {
            if (ShouldIgnoreFile(filePath, pattern))
            {
                return (true, ExclusionReason.IgnorePattern);
            }
        }

        return (false, ExclusionReason.NotExcluded);
    }

    /// <summary>
    /// Categorizes a file based on its characteristics.
    /// </summary>
    /// <param name="document">The document to categorize.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the categorization operation and contains the file category.</returns>
    public async Task<FileCategory> CategorizeFileAsync(Document document, CancellationToken cancellationToken = default)
    {
        return await Task.FromResult(GetFileCategory(filePath, document.Project.Name));
    }

    /// <summary>
    /// Gets basic file statistics.
    /// </summary>
    /// <param name="document">The document to analyze.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the analysis operation and contains the file statistics.</returns>
    public async Task<FileStatistics> GetFileStatisticsAsync(Document document, CancellationToken cancellationToken = default)
    {
        var fileInfo = new FileInfo(document.FilePath);
        var content = await File.ReadAllTextAsync(document.FilePath, cancellationToken);

        return new FileStatistics
        {
            LineCount = content.Split('\n').Length,
            CharacterCount = content.Length,
            SymbolCount = 0, // Would need full analysis to count symbols accurately
            FileSizeBytes = fileInfo.Length,
            FileExtension = Path.GetExtension(filePath),
            LastModified = fileInfo.LastWriteTime,
            IsGenerated = IsGeneratedFile(filePath),
            IsTestFile = IsTestProject(document.Project.Name),
            ComplexityScore = await EstimateAnalysisComplexityAsync(document, cancellationToken)
        };
    }

    /// <summary>
    /// Extracts symbols from a source file.
    /// </summary>
    /// <param name="document">The document to extract symbols from.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the extraction operation and contains a collection of symbols in the file.</returns>
    public async Task<IEnumerable<ISymbol>> ExtractSymbolsFromFileAsync(
        Document document,
        CancellationToken cancellationToken = default)
    {
        var syntaxTree = await document.GetSyntaxTreeAsync(cancellationToken);
        var root = await syntaxTree.GetRootAsync(cancellationToken);
        var semanticModel = await document.GetSemanticModelAsync(cancellationToken);

        var symbols = new List<ISymbol>();
        var nodes = root.DescendantNodes().Where(n => n is ClassDeclarationSyntax or
                                                                 MethodDeclarationSyntax or
                                                                 PropertyDeclarationSyntax or
                                                                 FieldDeclarationSyntax or
                                                                 InterfaceDeclarationSyntax or
                                                                 EnumDeclarationSyntax or
                                                                 StructDeclarationSyntax);

        foreach (var node in nodes)
        {
            var symbolInfo = semanticModel.GetDeclaredSymbol(node);
            if (symbolInfo?.Symbol != null)
            {
                symbols.Add(symbolInfo.Symbol);
            }
        }

        return symbols;
    }

    /// <summary>
    /// Estimates the complexity of analyzing a file.
    /// </summary>
    /// <param name="document">The document to analyze.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the estimation operation and contains the complexity score.</returns>
    public async Task<int> EstimateAnalysisComplexityAsync(Document document, CancellationToken cancellationToken = default)
    {
        var syntaxTree = await document.GetSyntaxTreeAsync(cancellationToken);
        var root = await syntaxTree.GetRootAsync(cancellationToken);

        // Simple complexity estimation based on nodes and depth
        var totalNodes = root.DescendantNodes().Count();
        var maxDepth = GetMaxNodeDepth(root);

        // Complexity score based on node count and nesting depth
        return (int)Math.Sqrt(totalNodes * maxDepth);
    }

    /// <summary>
    /// Gets the maximum depth of syntax nodes in a tree.
    /// </summary>
    /// <param name="node">The root node.</param>
    /// <returns>The maximum depth.</returns>
    private static int GetMaxNodeDepth(SyntaxNode node)
    {
        var maxDepth = 0;
        var stack = new Stack<(SyntaxNode node, int depth)>();
        stack.Push((node, 0));

        while (stack.Count > 0)
        {
            var (current, depth) = stack.Pop();
            maxDepth = Math.Max(maxDepth, depth);

            foreach (var child in current.ChildNodes())
            {
                stack.Push((child, depth + 1));
            }
        }

        return maxDepth;
    }
}