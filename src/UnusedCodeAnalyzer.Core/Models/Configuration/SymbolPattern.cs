using UnusedCodeAnalyzer.Core.Models.Enums;

namespace UnusedCodeAnalyzer.Core.Models.Configuration;

/// <summary>
/// Represents a symbol pattern for inclusion or exclusion rules.
/// </summary>
public class SymbolPattern : IPattern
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
    /// Gets or sets the symbol kinds this pattern applies to.
    /// </summary>
    public List<SymbolKind> SymbolKinds { get; set; } = new();

    /// <summary>
    /// Gets or sets the accessibility levels this pattern applies to.
    /// </summary>
    public List<Accessibility> AccessibilityLevels { get; set; } = new();

    /// <summary>
    /// Validates the symbol pattern according to data model rules.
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
                    if (!IsValidSymbolGlob(Pattern))
                    {
                        errors.Add($"Pattern is not a valid symbol glob pattern: {Pattern}");
                    }
                    break;
                case PatternType.Exact:
                    if (!IsValidSymbolName(Pattern))
                    {
                        errors.Add($"Pattern is not a valid C# symbol name: {Pattern}");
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

        // Validate SymbolKinds
        foreach (var kind in SymbolKinds)
        {
            if (!Enum.IsDefined(typeof(SymbolKind), kind))
            {
                errors.Add($"Invalid SymbolKind: {kind}");
            }
        }

        // Validate AccessibilityLevels
        foreach (var accessibility in AccessibilityLevels)
        {
            if (!Enum.IsDefined(typeof(Accessibility), accessibility))
            {
                errors.Add($"Invalid Accessibility: {accessibility}");
            }
        }

        return errors;
    }

    /// <summary>
    /// Gets whether the symbol pattern is valid.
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
    /// Checks if a string is a valid symbol glob pattern.
    /// </summary>
    private static bool IsValidSymbolGlob(string pattern)
    {
        if (string.IsNullOrWhiteSpace(pattern))
            return false;

        // Symbol glob patterns can use *, ? for matching parts of symbol names
        // and can include namespace separators (.)
        foreach (char c in pattern)
        {
            if (!char.IsLetterOrDigit(c) && c != '_' && c != '.' && c != '*' && c != '?' && c != '`')
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Checks if a string is a valid C# symbol name.
    /// </summary>
    private static bool IsValidSymbolName(string pattern)
    {
        if (string.IsNullOrWhiteSpace(pattern))
            return false;

        // Can be a simple name or fully qualified name with dots
        var parts = pattern.Split('.');
        foreach (var part in parts)
        {
            if (string.IsNullOrWhiteSpace(part))
                return false;

            // Allow for generic type parameters with ` and numbers
            if (!char.IsLetter(part[0]) && part[0] != '_')
                return false;

            for (int i = 1; i < part.Length; i++)
            {
                if (!char.IsLetterOrDigit(part[i]) && part[i] != '_' && part[i] != '`')
                {
                    // Allow numbers after ` for generic parameters
                    if (part[i] == '`' && i == part.LastIndexOf('`'))
                    {
                        // Check if remaining characters are digits
                        var genericPart = part.Substring(i + 1);
                        if (string.IsNullOrWhiteSpace(genericPart) || !genericPart.All(char.IsDigit))
                            return false;
                        break;
                    }
                    return false;
                }
            }
        }

        return true;
    }
}