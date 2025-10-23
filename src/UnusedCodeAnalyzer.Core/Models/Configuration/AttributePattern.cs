using UnusedCodeAnalyzer.Core.Models.Enums;

namespace UnusedCodeAnalyzer.Core.Models.Configuration;

/// <summary>
/// Represents an attribute pattern for inclusion or exclusion rules.
/// </summary>
public class AttributePattern : IPattern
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
    /// Gets or sets the symbol kinds this attribute pattern applies to.
    /// </summary>
    public List<SymbolKind> SymbolKinds { get; set; } = new();

    /// <summary>
    /// Gets or sets whether inherited attributes should be considered.
    /// </summary>
    public bool IncludeInherited { get; set; } = true;

    /// <summary>
    /// Validates the attribute pattern according to data model rules.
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
                    if (!IsValidAttributeGlob(Pattern))
                    {
                        errors.Add($"Pattern is not a valid attribute glob pattern: {Pattern}");
                    }
                    break;
                case PatternType.Exact:
                    if (!IsValidAttributeName(Pattern))
                    {
                        errors.Add($"Pattern is not a valid attribute name: {Pattern}");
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

        // Attribute patterns typically apply to specific symbol kinds
        var applicableKinds = new[]
        {
            SymbolKind.Class, SymbolKind.Interface, SymbolKind.Struct, SymbolKind.Enum,
            SymbolKind.Method, SymbolKind.Property, SymbolKind.Field, SymbolKind.Event,
            SymbolKind.Constructor, SymbolKind.Delegate
        };

        foreach (var kind in SymbolKinds)
        {
            if (!applicableKinds.Contains(kind))
            {
                errors.Add($"SymbolKind {kind} is not applicable to attribute patterns");
            }
        }

        return errors;
    }

    /// <summary>
    /// Gets whether the attribute pattern is valid.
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
    /// Checks if a string is a valid attribute glob pattern.
    /// </summary>
    private static bool IsValidAttributeGlob(string pattern)
    {
        if (string.IsNullOrWhiteSpace(pattern))
            return false;

        // Attribute glob patterns can use *, ? for matching attribute names
        // and can include namespace separators (.)
        foreach (char c in pattern)
        {
            if (!char.IsLetterOrDigit(c) && c != '_' && c != '.' && c != '*' && c != '?')
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Checks if a string is a valid attribute name.
    /// </summary>
    private static bool IsValidAttributeName(string pattern)
    {
        if (string.IsNullOrWhiteSpace(pattern))
            return false;

        // Can be a simple attribute name or fully qualified name with dots
        var parts = pattern.Split('.');
        foreach (var part in parts)
        {
            if (string.IsNullOrWhiteSpace(part))
                return false;

            if (!char.IsLetter(part[0]) && part[0] != '_')
                return false;

            for (int i = 1; i < part.Length; i++)
            {
                if (!char.IsLetterOrDigit(part[i]) && part[i] != '_')
                {
                    return false;
                }
            }
        }

        // Attribute names should end with "Attribute" (convention)
        var lastPart = parts.Last();
        if (!lastPart.EndsWith("Attribute", StringComparison.OrdinalIgnoreCase))
        {
            // Allow for attributes that don't follow the convention
            // but this could be a warning in practice
        }

        return true;
    }

    /// <summary>
    /// Gets whether this pattern matches the given attribute name.
    /// </summary>
    public bool Matches(string attributeName)
    {
        if (string.IsNullOrWhiteSpace(attributeName))
            return false;

        return Type switch
        {
            PatternType.Exact => string.Equals(Pattern, attributeName, StringComparison.OrdinalIgnoreCase),
            PatternType.Glob => MatchesGlob(Pattern, attributeName),
            PatternType.Regex => MatchesRegex(Pattern, attributeName),
            _ => false
        };
    }

    /// <summary>
    /// Simple glob matching implementation.
    /// </summary>
    private static bool MatchesGlob(string pattern, string input)
    {
        // Basic implementation - in practice this would be more sophisticated
        var regexPattern = pattern
            .Replace(".", @"\.")
            .Replace("*", ".*")
            .Replace("?", ".");

        return System.Text.RegularExpressions.Regex.IsMatch(input, $"^{regexPattern}$",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase);
    }

    /// <summary>
    /// Regex matching implementation.
    /// </summary>
    private static bool MatchesRegex(string pattern, string input)
    {
        try
        {
            return System.Text.RegularExpressions.Regex.IsMatch(input, pattern,
                System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        }
        catch
        {
            return false;
        }
    }
}