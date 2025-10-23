using UnusedCodeAnalyzer.Core.Models.Enums;

namespace UnusedCodeAnalyzer.Core.Models.Configuration;

/// <summary>
/// Represents the configuration for ignore rules and exclusion patterns.
/// </summary>
public class IgnoreConfiguration
{
    /// <summary>
    /// Gets or sets the list of file patterns to exclude.
    /// </summary>
    public List<FilePattern> FilePatterns { get; set; } = new();

    /// <summary>
    /// Gets or sets the list of symbol patterns to exclude.
    /// </summary>
    public List<SymbolPattern> SymbolPatterns { get; set; } = new();

    /// <summary>
    /// Gets or sets the list of project patterns to exclude.
    /// </summary>
    public List<ProjectPattern> ProjectPatterns { get; set; } = new();

    /// <summary>
    /// Gets or sets the list of reflection patterns to exclude.
    /// </summary>
    public List<ReflectionPattern> ReflectionPatterns { get; set; } = new();

    /// <summary>
    /// Gets or sets the list of attribute patterns to exclude.
    /// </summary>
    public List<AttributePattern> AttributePatterns { get; set; } = new();

    /// <summary>
    /// Gets or sets the path to the ignore file (.unusedignore).
    /// </summary>
    public string? IgnoreFilePath { get; set; }

    /// <summary>
    /// Validates the ignore configuration according to data model rules.
    /// </summary>
    /// <returns>A list of validation errors, empty if valid.</returns>
    public List<string> Validate()
    {
        var errors = new List<string>();

        // Pattern lists must not contain duplicate patterns
        var filePatternStrings = FilePatterns.Select(p => p.Pattern).Where(p => !string.IsNullOrEmpty(p)).ToList();
        var duplicateFilePatterns = filePatternStrings.GroupBy(p => p)
            .Where(g => g.Count() > 1)
            .Select(g => g.Key);

        foreach (var duplicate in duplicateFilePatterns)
        {
            errors.Add($"Duplicate file pattern found: {duplicate}");
        }

        var symbolPatternStrings = SymbolPatterns.Select(p => p.Pattern).Where(p => !string.IsNullOrEmpty(p)).ToList();
        var duplicateSymbolPatterns = symbolPatternStrings.GroupBy(p => p)
            .Where(g => g.Count() > 1)
            .Select(g => g.Key);

        foreach (var duplicate in duplicateSymbolPatterns)
        {
            errors.Add($"Duplicate symbol pattern found: {duplicate}");
        }

        // All patterns must be valid regex or glob patterns
        var patternValidators = new List<(string Type, List<IPattern> Patterns, string Name)>
        {
            ("File", FilePatterns.Cast<IPattern>().ToList(), "FilePatterns"),
            ("Symbol", SymbolPatterns.Cast<IPattern>().ToList(), "SymbolPatterns"),
            ("Project", ProjectPatterns.Cast<IPattern>().ToList(), "ProjectPatterns"),
            ("Reflection", ReflectionPatterns.Cast<IPattern>().ToList(), "ReflectionPatterns"),
            ("Attribute", AttributePatterns.Cast<IPattern>().ToList(), "AttributePatterns")
        };

        foreach (var (type, patterns, name) in patternValidators)
        {
            for (int i = 0; i < patterns.Count; i++)
            {
                var pattern = patterns[i];
                var patternErrors = pattern.Validate();
                errors.AddRange(patternErrors.Select(e => $"{name}[{i}].{e}"));
            }
        }

        // Validate ignore file path if provided
        if (!string.IsNullOrWhiteSpace(IgnoreFilePath))
        {
            if (!File.Exists(IgnoreFilePath))
            {
                errors.Add($"IgnoreFilePath does not exist: {IgnoreFilePath}");
            }
            else if (!IgnoreFilePath.EndsWith(".unusedignore", StringComparison.OrdinalIgnoreCase))
            {
                errors.Add($"IgnoreFilePath should be a .unusedignore file: {IgnoreFilePath}");
            }
        }

        // No conflicting patterns allowed
        var conflictingFilePatterns = FindConflictingPatterns(FilePatterns);
        foreach (var conflict in conflictingFilePatterns)
        {
            errors.Add($"Conflicting file patterns: {conflict}");
        }

        return errors;
    }

    /// <summary>
    /// Gets whether the ignore configuration is valid.
    /// </summary>
    public bool IsValid => !Validate().Any();

    /// <summary>
    /// Finds conflicting patterns within a pattern list.
    /// </summary>
    private static List<string> FindConflictingPatterns<T>(List<T> patterns) where T : class, IPattern
    {
        var conflicts = new List<string>();
        var includePatterns = patterns.Where(p => p is FilePattern fp && fp.Include).ToList();
        var excludePatterns = patterns.Where(p => p is FilePattern fp && !fp.Include).ToList();

        // Check if any exclude pattern overrides an include pattern
        foreach (var include in includePatterns)
        {
            foreach (var exclude in excludePatterns)
            {
                if (PatternsConflict(include.Pattern, exclude.Pattern))
                {
                    conflicts.Add($"Include pattern '{include.Pattern}' conflicts with exclude pattern '{exclude.Pattern}'");
                }
            }
        }

        return conflicts;
    }

    /// <summary>
    /// Checks if two patterns conflict with each other.
    /// </summary>
    private static bool PatternsConflict(string pattern1, string pattern2)
    {
        // Simple check - in a real implementation, this would be more sophisticated
        // considering glob patterns, regex patterns, etc.
        return pattern1.Equals(pattern2, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Creates a default ignore configuration.
    /// </summary>
    public static IgnoreConfiguration Default => new()
    {
        FilePatterns =
        [
            new FilePattern
            {
                Pattern = "**/*.Designer.cs",
                Type = PatternType.Glob,
                Include = false,
                Description = "Generated designer files"
            },
            new FilePattern
            {
                Pattern = "**/*.g.cs",
                Type = PatternType.Glob,
                Include = false,
                Description = "Generated files"
            },
            new FilePattern
            {
                Pattern = "**/obj/**",
                Type = PatternType.Glob,
                Include = false,
                Description = "Build output directories"
            },
            new FilePattern
            {
                Pattern = "**/bin/**",
                Type = PatternType.Glob,
                Include = false,
                Description = "Build output directories"
            }
        ],
        SymbolPatterns = [],
        ProjectPatterns = [],
        ReflectionPatterns = [],
        AttributePatterns =
        [
            new AttributePattern
            {
                Pattern = "System.ObsoleteAttribute",
                Type = PatternType.Exact,
                Include = false,
                Description = "Obsolete members"
            }
        ]
    };
}