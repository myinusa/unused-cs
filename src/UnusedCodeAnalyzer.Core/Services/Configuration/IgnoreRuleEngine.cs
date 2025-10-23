using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.Extensions.Logging;
using UnusedCodeAnalyzer.Core.Interfaces;
using UnusedCodeAnalyzer.Core.Models.Configuration;
using UnusedCodeAnalyzer.Core.Models.Enums;

namespace UnusedCodeAnalyzer.Core.Services.Configuration;

/// <summary>
/// Service for evaluating ignore rules and exclusion patterns for files, symbols, and projects.
/// </summary>
public class IgnoreRuleEngine : IIgnoreRuleEngine
{
    private readonly ILogger<IgnoreRuleEngine> _logger;
    private readonly Dictionary<PatternType, Func<string, string, bool>> _patternMatchers;
    private readonly Dictionary<string, Regex> _compiledRegexCache;

    /// <summary>
    /// Initializes a new instance of the <see cref="IgnoreRuleEngine"/> class.
    /// </summary>
    /// <param name="logger">The logger.</param>
    public IgnoreRuleEngine(ILogger<IgnoreRuleEngine> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _compiledRegexCache = new Dictionary<string, Regex>();

        // Initialize pattern matchers
        _patternMatchers = new Dictionary<PatternType, Func<string, string, bool>>
        {
            [PatternType.Glob] = MatchesGlobPattern,
            [PatternType.Regex] = MatchesRegexPattern,
            [PatternType.Exact] = MatchesExactPattern,
            [PatternType.Contains] = MatchesContainsPattern,
            [PatternType.StartsWith] = MatchesStartsWithPattern,
            [PatternType.EndsWith] = MatchesEndsWithPattern
        };
    }

    /// <summary>
    /// Determines if a symbol should be ignored based on ignore rules.
    /// </summary>
    /// <param name="symbol">The symbol to check.</param>
    /// <param name="configuration">The ignore configuration.</param>
    /// <returns>True if the symbol should be ignored, false otherwise.</returns>
    public bool ShouldIgnoreSymbol(ISymbol symbol, IgnoreConfiguration configuration)
    {
        if (symbol == null)
        {
            throw new ArgumentNullException(nameof(symbol));
        }

        if (configuration == null)
        {
            return false;
        }

        var symbolName = symbol.Name;
        var fullyQualifiedName = symbol.ToDisplayString();

        _logger.LogTrace("Checking if symbol should be ignored: {SymbolName}", symbolName);

        // Check symbol patterns
        if (configuration.SymbolPatterns != null)
        {
            foreach (var pattern in configuration.SymbolPatterns.Where(p => !p.Include))
            {
                if (MatchesPattern(pattern.Pattern, pattern.Type, symbolName) ||
                    MatchesPattern(pattern.Pattern, pattern.Type, fullyQualifiedName))
                {
                    _logger.LogDebug("Symbol {SymbolName} matches ignore pattern: {Pattern}", symbolName, pattern.Pattern);
                    return true;
                }
            }
        }

        // Check attribute patterns
        if (MatchesAttributePattern(symbol, configuration))
        {
            _logger.LogDebug("Symbol {SymbolName} matches attribute ignore pattern", symbolName);
            return true;
        }

        // Check reflection patterns
        if (MatchesReflectionPattern(symbol, configuration))
        {
            _logger.LogDebug("Symbol {SymbolName} matches reflection ignore pattern", symbolName);
            return true;
        }

        return false;
    }

    /// <summary>
    /// Determines if a file should be ignored based on ignore rules.
    /// </summary>
    /// <param name="document">The document representing the file to check.</param>
    /// <param name="configuration">The ignore configuration.</param>
    /// <returns>True if the file should be ignored, along with the exclusion reason.</returns>
    public (bool ShouldIgnore, ExclusionReason Reason) ShouldIgnoreFile(Document document, IgnoreConfiguration configuration)
    {
        if (document == null)
        {
            throw new ArgumentNullException(nameof(document));
        }

        if (configuration == null)
        {
            return (false, ExclusionReason.NotExcluded);
        }

        var filePath = document.FilePath;
        var fileName = Path.GetFileName(filePath);

        _logger.LogTrace("Checking if file should be ignored: {FilePath}", filePath);

        // Check file patterns
        if (configuration.FilePatterns != null)
        {
            foreach (var pattern in configuration.FilePatterns.Where(p => !p.Include))
            {
                if (MatchesPattern(pattern.Pattern, pattern.Type, filePath) ||
                    MatchesPattern(pattern.Pattern, pattern.Type, fileName))
                {
                    _logger.LogDebug("File {FilePath} matches ignore pattern: {Pattern}", filePath, pattern.Pattern);
                    return (true, ExclusionReason.IgnorePattern);
                }
            }
        }

        // Check if it's a generated file
        if (IsGeneratedFile(filePath))
        {
            return (true, ExclusionReason.GeneratedCode);
        }

        // Check if it's a test file
        if (IsTestFile(filePath))
        {
            return (true, ExclusionReason.TestFile);
        }

        return (false, ExclusionReason.NotExcluded);
    }

    /// <summary>
    /// Determines if a project should be ignored based on ignore rules.
    /// </summary>
    /// <param name="project">The project to check.</param>
    /// <param name="configuration">The ignore configuration.</param>
    /// <returns>True if the project should be ignored, false otherwise.</returns>
    public bool ShouldIgnoreProject(Project project, IgnoreConfiguration configuration)
    {
        if (project == null)
        {
            throw new ArgumentNullException(nameof(project));
        }

        if (configuration == null)
        {
            return false;
        }

        var projectPath = project.FilePath;
        var projectName = project.Name;

        _logger.LogTrace("Checking if project should be ignored: {ProjectName}", projectName);

        // Check project patterns
        if (configuration.ProjectPatterns != null)
        {
            foreach (var pattern in configuration.ProjectPatterns.Where(p => !p.Include))
            {
                if (MatchesPattern(pattern.Pattern, pattern.Type, projectPath) ||
                    MatchesPattern(pattern.Pattern, pattern.Type, projectName))
                {
                    _logger.LogDebug("Project {ProjectName} matches ignore pattern: {Pattern}", projectName, pattern.Pattern);
                    return true;
                }
            }
        }

        // Check if it's a test project
        if (IsTestProject(project))
        {
            _logger.LogDebug("Project {ProjectName} identified as test project", projectName);
            return true;
        }

        return false;
    }

    /// <summary>
    /// Evaluates reflection patterns to determine if a symbol might be accessed through reflection.
    /// </summary>
    /// <param name="symbol">The symbol to check.</param>
    /// <param name="configuration">The ignore configuration.</param>
    /// <returns>True if the symbol might be accessed through reflection.</returns>
    public bool MatchesReflectionPattern(ISymbol symbol, IgnoreConfiguration configuration)
    {
        if (symbol == null || configuration?.ReflectionPatterns == null)
        {
            return false;
        }

        var symbolName = symbol.Name;
        var fullyQualifiedName = symbol.ToDisplayString();

        foreach (var pattern in configuration.ReflectionPatterns.Where(p => !p.Include))
        {
            if (MatchesPattern(pattern.Pattern, pattern.Type, symbolName) ||
                MatchesPattern(pattern.Pattern, pattern.Type, fullyQualifiedName))
            {
                _logger.LogDebug("Symbol {SymbolName} matches reflection pattern: {Pattern}", symbolName, pattern.Pattern);
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Evaluates attribute patterns to determine if a symbol should be ignored based on its attributes.
    /// </summary>
    /// <param name="symbol">The symbol to check.</param>
    /// <param name="configuration">The ignore configuration.</param>
    /// <returns>True if the symbol should be ignored based on attributes.</returns>
    public bool MatchesAttributePattern(ISymbol symbol, IgnoreConfiguration configuration)
    {
        if (symbol == null || configuration?.AttributePatterns == null)
        {
            return false;
        }

        var attributes = symbol.GetAttributes();

        foreach (var attribute in attributes)
        {
            var attributeName = attribute.AttributeClass?.Name ?? string.Empty;

            foreach (var pattern in configuration.AttributePatterns.Where(p => !p.Include))
            {
                if (MatchesPattern(pattern.Pattern, pattern.Type, attributeName))
                {
                    _logger.LogDebug("Symbol {SymbolName} has attribute {AttributeName} matching pattern: {Pattern}",
                        symbol.Name, attributeName, pattern.Pattern);
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>
    /// Gets all ignore reasons for a symbol.
    /// </summary>
    /// <param name="symbol">The symbol to check.</param>
    /// <param name="configuration">The ignore configuration.</param>
    /// <returns>A collection of reasons why the symbol should be ignored.</returns>
    public IEnumerable<string> GetIgnoreReasons(ISymbol symbol, IgnoreConfiguration configuration)
    {
        if (symbol == null || configuration == null)
        {
            yield break;
        }

        var symbolName = symbol.Name;
        var fullyQualifiedName = symbol.ToDisplayString();

        // Check symbol patterns
        if (configuration.SymbolPatterns != null)
        {
            foreach (var pattern in configuration.SymbolPatterns.Where(p => !p.Include))
            {
                if (MatchesPattern(pattern.Pattern, pattern.Type, symbolName) ||
                    MatchesPattern(pattern.Pattern, pattern.Type, fullyQualifiedName))
                {
                    yield return $"Matches symbol ignore pattern: {pattern.Pattern} ({pattern.Description})";
                }
            }
        }

        // Check attribute patterns
        if (configuration.AttributePatterns != null)
        {
            var attributes = symbol.GetAttributes();
            foreach (var attribute in attributes)
            {
                var attributeName = attribute.AttributeClass?.Name ?? string.Empty;
                foreach (var pattern in configuration.AttributePatterns.Where(p => !p.Include))
                {
                    if (MatchesPattern(pattern.Pattern, pattern.Type, attributeName))
                    {
                        yield return $"Has attribute {attributeName} matching pattern: {pattern.Pattern} ({pattern.Description})";
                    }
                }
            }
        }

        // Check reflection patterns
        if (configuration.ReflectionPatterns != null)
        {
            foreach (var pattern in configuration.ReflectionPatterns.Where(p => !p.Include))
            {
                if (MatchesPattern(pattern.Pattern, pattern.Type, symbolName) ||
                    MatchesPattern(pattern.Pattern, pattern.Type, fullyQualifiedName))
                {
                    yield return $"Matches reflection pattern: {pattern.Pattern} ({pattern.Description})";
                }
            }
        }
    }

    /// <summary>
    /// Tests ignore patterns against a sample file or symbol.
    /// </summary>
    /// <param name="pattern">The pattern to test.</param>
    /// <param name="testTarget">The target to test against.</param>
    /// <param name="configuration">The ignore configuration.</param>
    /// <returns>The result of the pattern test.</returns>
    public PatternTestResult TestPattern(IPattern pattern, string testTarget, IgnoreConfiguration configuration)
    {
        if (pattern == null)
        {
            throw new ArgumentNullException(nameof(pattern));
        }

        if (string.IsNullOrEmpty(testTarget))
        {
            throw new ArgumentException("Test target cannot be null or empty.", nameof(testTarget));
        }

        var matches = MatchesPattern(pattern.Pattern, pattern.Type, testTarget);

        return new PatternTestResult
        {
            Matches = matches,
            Pattern = pattern.Pattern,
            Target = testTarget,
            PatternType = pattern.Type,
            Include = pattern.Include,
            Details = matches
                ? $"Pattern '{pattern.Pattern}' of type '{pattern.Type}' matches target '{testTarget}'"
                : $"Pattern '{pattern.Pattern}' of type '{pattern.Type}' does not match target '{testTarget}'"
        };
    }

    /// <summary>
    /// Validates ignore rules for consistency and potential conflicts.
    /// </summary>
    /// <param name="configuration">The ignore configuration to validate.</param>
    /// <returns>A list of validation warnings and errors.</returns>
    public IEnumerable<string> ValidateIgnoreRules(IgnoreConfiguration configuration)
    {
        if (configuration == null)
        {
            yield return "Ignore configuration cannot be null";
            yield break;
        }

        var warnings = new List<string>();

        // Check for conflicting patterns
        if (configuration.FilePatterns != null)
        {
            var filePatternGroups = configuration.FilePatterns
                .Where(p => !string.IsNullOrEmpty(p.Pattern))
                .GroupBy(p => p.Pattern.ToLowerInvariant());

            foreach (var group in filePatternGroups.Where(g => g.Count() > 1))
            {
                var hasConflicts = group.Any(p => p.Include) && group.Any(p => !p.Include);
                if (hasConflicts)
                {
                    warnings.Add($"Conflicting file patterns found for '{group.Key}': both include and exclude rules specified");
                }
            }
        }

        // Check for invalid regex patterns
        if (configuration.SymbolPatterns != null)
        {
            foreach (var pattern in configuration.SymbolPatterns.Where(p => p.Type == PatternType.Regex))
            {
                try
                {
                    _ = new Regex(pattern.Pattern);
                }
                catch (RegexParseException ex)
                {
                    warnings.Add($"Invalid regex pattern '{pattern.Pattern}': {ex.Message}");
                }
            }
        }

        // Check for very broad patterns that might exclude too much
        if (configuration.FilePatterns != null)
        {
            var broadPatterns = configuration.FilePatterns
                .Where(p => !p.Include && (p.Pattern == "*" || p.Pattern == "**/*" || p.Pattern == "**"));

            foreach (var pattern in broadPatterns)
            {
                warnings.Add($"Very broad file pattern '{pattern.Pattern}' might exclude too many files");
            }
        }

        if (warnings.Any())
        {
            foreach (var warning in warnings)
            {
                yield return warning;
            }
        }
    }

    /// <summary>
    /// Gets the effective ignore rules after merging and resolving conflicts.
    /// </summary>
    /// <param name="configuration">The ignore configuration.</param>
    /// <returns>The effective ignore rules.</returns>
    public EffectiveIgnoreRules GetEffectiveRules(IgnoreConfiguration configuration)
    {
        if (configuration == null)
        {
            return new EffectiveIgnoreRules();
        }

        var effectiveRules = new EffectiveIgnoreRules();
        var validationWarnings = ValidateIgnoreRules(configuration).ToList();

        // Resolve file pattern conflicts (exclude takes precedence over include)
        if (configuration.FilePatterns != null)
        {
            var filePatternGroups = configuration.FilePatterns
                .Where(p => !string.IsNullOrEmpty(p.Pattern))
                .GroupBy(p => p.Pattern.ToLowerInvariant())
                .ToDictionary(g => g.Key, g => g.ToList());

            foreach (var group in filePatternGroups.Values)
            {
                // If there are conflicts, exclude takes precedence
                var hasExclude = group.Any(p => !p.Include);
                var effectivePattern = hasExclude
                    ? group.First(p => !p.Include)
                    : group.First();

                if (!effectiveRules.FilePatterns.Any(p => p.Pattern.Equals(effectivePattern.Pattern, StringComparison.OrdinalIgnoreCase)))
                {
                    effectiveRules.FilePatterns.Add(effectivePattern);
                }

                if (hasExclude && group.Any(p => p.Include))
                {
                    effectiveRules.ResolvedConflicts.Add(
                        $"File pattern conflict resolved for '{effectivePattern.Pattern}': exclude takes precedence over include");
                }
            }
        }

        // Copy other pattern types (no conflicts expected)
        if (configuration.SymbolPatterns != null)
        {
            effectiveRules.SymbolPatterns.AddRange(configuration.SymbolPatterns);
        }

        if (configuration.ProjectPatterns != null)
        {
            effectiveRules.ProjectPatterns.AddRange(configuration.ProjectPatterns);
        }

        if (configuration.ReflectionPatterns != null)
        {
            effectiveRules.ReflectionPatterns.AddRange(configuration.ReflectionPatterns);
        }

        if (configuration.AttributePatterns != null)
        {
            effectiveRules.AttributePatterns.AddRange(configuration.AttributePatterns);
        }

        effectiveRules.Warnings.AddRange(validationWarnings);

        return effectiveRules;
    }

    /// <summary>
    /// Matches a target string against a pattern using the specified pattern type.
    /// </summary>
    private bool MatchesPattern(string pattern, PatternType patternType, string target)
    {
        if (string.IsNullOrEmpty(pattern) || string.IsNullOrEmpty(target))
        {
            return false;
        }

        if (_patternMatchers.TryGetValue(patternType, out var matcher))
        {
            return matcher(pattern, target);
        }

        _logger.LogWarning("Unknown pattern type: {PatternType}", patternType);
        return false;
    }

    /// <summary>
    /// Matches a glob pattern against a target string.
    /// </summary>
    private bool MatchesGlobPattern(string pattern, string target)
    {
        // Convert glob pattern to regex
        var regexPattern = "^" + Regex.Escape(pattern)
            .Replace(@"\*\*", ".*")
            .Replace(@"\*", "[^/]*")
            .Replace(@"\?", "[^/]") + "$";

        var regex = GetCompiledRegex(regexPattern, RegexOptions.IgnoreCase);
        return regex.IsMatch(target);
    }

    /// <summary>
    /// Matches a regex pattern against a target string.
    /// </summary>
    private bool MatchesRegexPattern(string pattern, string target)
    {
        var regex = GetCompiledRegex(pattern, RegexOptions.IgnoreCase);
        return regex.IsMatch(target);
    }

    /// <summary>
    /// Matches an exact pattern against a target string.
    /// </summary>
    private bool MatchesExactPattern(string pattern, string target)
    {
        return string.Equals(pattern, target, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Matches a contains pattern against a target string.
    /// </summary>
    private bool MatchesContainsPattern(string pattern, string target)
    {
        return target.Contains(pattern, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Matches a starts-with pattern against a target string.
    /// </summary>
    private bool MatchesStartsWithPattern(string pattern, string target)
    {
        return target.StartsWith(pattern, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Matches an ends-with pattern against a target string.
    /// </summary>
    private bool MatchesEndsWithPattern(string pattern, string target)
    {
        return target.EndsWith(pattern, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Gets a compiled regex from cache or creates a new one.
    /// </summary>
    private Regex GetCompiledRegex(string pattern, RegexOptions options)
    {
        var key = $"{pattern}_{options}";
        if (!_compiledRegexCache.TryGetValue(key, out var regex))
        {
            regex = new Regex(pattern, options, TimeSpan.FromSeconds(1));
            _compiledRegexCache[key] = regex;
        }

        return regex;
    }

    /// <summary>
    /// Determines if a file is a generated file based on common patterns.
    /// </summary>
    private bool IsGeneratedFile(string filePath)
    {
        var fileName = Path.GetFileName(filePath);

        var generatedPatterns = new[]
        {
            "*.g.cs",
            "*.generated.cs",
            "*.Designer.cs",
            "*.designer.cs",
            "*.temp.cs",
            "*TemporaryGeneratedFile_*"
        };

        return generatedPatterns.Any(pattern => MatchesGlobPattern(pattern, fileName));
    }

    /// <summary>
    /// Determines if a file is a test file based on common patterns.
    /// </summary>
    private bool IsTestFile(string filePath)
    {
        var fileName = Path.GetFileName(filePath);
        var directory = Path.GetDirectoryName(filePath) ?? string.Empty;

        var testPatterns = new[]
        {
            "*Test*.cs",
            "*test*.cs",
            "*Tests*.cs",
            "*tests*.cs",
            "*.Test.cs",
            "*.Tests.cs",
            "test_*",
            "Test_*"
        };

        var directoryPatterns = new[]
        {
            "*/test/*",
            "*/tests/*",
            "*/Test/*",
            "*/Tests/*",
            "*Test*/*",
            "*test*/*"
        };

        return testPatterns.Any(pattern => MatchesGlobPattern(pattern, fileName)) ||
               directoryPatterns.Any(pattern => MatchesGlobPattern(pattern, filePath));
    }

    /// <summary>
    /// Determines if a project is a test project based on common patterns.
    /// </summary>
    private bool IsTestProject(Project project)
    {
        var projectName = project.Name;
        var projectPath = project.FilePath;

        var testPatterns = new[]
        {
            "*Test*",
            "*test*",
            "*Tests*",
            "*tests*",
            "*.Test*",
            "*.Tests*"
        };

        return testPatterns.Any(pattern => MatchesGlobPattern(pattern, projectName)) ||
               testPatterns.Any(pattern => MatchesGlobPattern(pattern, projectPath));
    }
}