using UnusedCodeAnalyzer.Core.Models.Enums;

namespace UnusedCodeAnalyzer.Core.Models.Configuration;

/// <summary>
/// Represents a file pattern for inclusion or exclusion rules.
/// </summary>
public class FilePattern : IPattern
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
    /// Validates the file pattern according to data model rules.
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
                    if (!IsValidGlob(Pattern))
                    {
                        errors.Add($"Pattern is not a valid glob pattern: {Pattern}");
                    }
                    break;
                case PatternType.Wildcard:
                    if (!IsValidWildcard(Pattern))
                    {
                        errors.Add($"Pattern is not a valid wildcard pattern: {Pattern}");
                    }
                    break;
                case PatternType.Exact:
                    // Exact patterns can be any non-empty string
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

        return errors;
    }

    /// <summary>
    /// Gets whether the file pattern is valid.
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
    /// Checks if a string is a valid glob pattern.
    /// </summary>
    private static bool IsValidGlob(string pattern)
    {
        if (string.IsNullOrWhiteSpace(pattern))
            return false;

        // Basic glob validation - allows *, ?, [], {} and character classes
        var validChars = new HashSet<char>(Path.GetInvalidFileNameChars());
        validChars.UnionWith(Path.GetInvalidPathChars());

        // Glob-specific characters
        var globChars = new[] { '*', '?', '[', ']', '{', '}', ',' };

        foreach (char c in pattern)
        {
            if (!char.IsLetterOrDigit(c) && !char.IsWhiteSpace(c) &&
                !Path.DirectorySeparatorChar.Equals(c) && !Path.AltDirectorySeparatorChar.Equals(c) &&
                !globChars.Contains(c) && !validChars.Contains(c) &&
                c != '.' && c != '_' && c != '-')
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Checks if a string is a valid wildcard pattern.
    /// </summary>
    private static bool IsValidWildcard(string pattern)
    {
        if (string.IsNullOrWhiteSpace(pattern))
            return false;

        // Basic wildcard validation - allows * and ?
        var validChars = new HashSet<char>(Path.GetInvalidFileNameChars());
        validChars.UnionWith(Path.GetInvalidPathChars());

        foreach (char c in pattern)
        {
            if (!char.IsLetterOrDigit(c) && !char.IsWhiteSpace(c) &&
                !Path.DirectorySeparatorChar.Equals(c) && !Path.AltDirectorySeparatorChar.Equals(c) &&
                c != '*' && c != '?' && !validChars.Contains(c))
            {
                return false;
            }
        }

        return true;
    }
}