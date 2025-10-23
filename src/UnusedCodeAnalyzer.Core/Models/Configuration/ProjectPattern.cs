using UnusedCodeAnalyzer.Core.Models.Enums;

namespace UnusedCodeAnalyzer.Core.Models.Configuration;

/// <summary>
/// Represents a project pattern for inclusion or exclusion rules.
/// </summary>
public class ProjectPattern : IPattern
{
    /// <summary>
    /// Gets or sets the pattern string.
    /// </summary>
    public string Pattern { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the type of pattern.
    /// </summary>
    public PatternType Type { get; set; }

    /// <summary>
    /// Gets or sets whether this pattern includes (true) or excludes (false) matching items.
    /// </summary>
    public bool Include { get; set; }

    /// <summary>
    /// Gets or sets a description of what this pattern matches.
    /// </summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the target frameworks this pattern applies to.
    /// </summary>
    public List<string> TargetFrameworks { get; set; } = new();

    /// <summary>
    /// Validates the project pattern according to data model rules.
    /// </summary>
    /// <returns>A list of validation errors, empty if valid.</returns>
    public List<string> Validate()
    {
        var errors = new List<string>();

        // Pattern must be non-empty and syntactically valid
        if (string.IsNullOrWhiteSpace(Pattern))
        {
            errors.Add("Pattern cannot be null or empty");
        }
        else
        {
            // Validate pattern syntax based on type
            switch (Type)
            {
                case PatternType.Regex:
                    if (!IsValidRegex(Pattern))
                    {
                        errors.Add($"Pattern is not a valid regular expression: {Pattern}");
                    }
                    break;
                case PatternType.Glob:
                    if (!IsValidProjectGlob(Pattern))
                    {
                        errors.Add($"Pattern is not a valid project glob pattern: {Pattern}");
                    }
                    break;
                case PatternType.Exact:
                    if (!IsValidProjectName(Pattern))
                    {
                        errors.Add($"Pattern is not a valid project name: {Pattern}");
                    }
                    break;
                default:
                    errors.Add($"Unknown pattern type: {Type}");
                    break;
            }
        }

        // Description must be provided for complex patterns
        if (string.IsNullOrWhiteSpace(Description) &&
            (Type == PatternType.Regex || Type == PatternType.Glob))
        {
            errors.Add("Description should be provided for complex patterns (Regex or Glob)");
        }

        // Validate TargetFrameworks
        foreach (var framework in TargetFrameworks)
        {
            if (string.IsNullOrWhiteSpace(framework))
            {
                errors.Add("TargetFrameworks cannot contain empty strings");
            }
        }

        return errors;
    }

    /// <summary>
    /// Gets whether the project pattern is valid.
    /// </summary>
    public bool IsValid => !Validate().Any();

    /// <summary>
    /// Checks if a string is a valid regular expression.
    /// </summary>
    private static bool IsValidRegex(string pattern)
    {
        try
        {
            _ = new System.Text.RegularExpressions.Regex(pattern);
            return true;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Checks if a string is a valid project glob pattern.
    /// </summary>
    private static bool IsValidProjectGlob(string pattern)
    {
        if (string.IsNullOrWhiteSpace(pattern))
            return false;

        // Project glob patterns can use *, ? for matching parts of project names
        // and can include directory separators
        foreach (char c in pattern)
        {
            if (!char.IsLetterOrDigit(c) && c != '_' && c != '.' && c != '-' &&
                c != '*' && c != '?' && c != Path.DirectorySeparatorChar &&
                c != Path.AltDirectorySeparatorChar)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Checks if a string is a valid project name.
    /// </summary>
    private static bool IsValidProjectName(string pattern)
    {
        if (string.IsNullOrWhiteSpace(pattern))
            return false;

        // Can be a project name or relative/absolute path
        if (Path.IsPathRooted(pattern))
        {
            // Absolute path - check if valid file path
            try
            {
                _ = Path.GetFullPath(pattern);
                return true;
            }
            catch
            {
                return false;
            }
        }
        else
        {
            // Relative path or project name - basic validation
            var invalidChars = Path.GetInvalidFileNameChars();
            return !pattern.Any(c => invalidChars.Contains(c));
        }
    }
}