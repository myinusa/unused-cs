using UnusedCodeAnalyzer.Core.Models.Enums;

namespace UnusedCodeAnalyzer.Core.Models.Configuration;

/// <summary>
/// Represents a reflection pattern for detecting dynamic code access.
/// </summary>
public class ReflectionPattern : IPattern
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
    /// Gets or sets the reflection API methods this pattern applies to.
    /// </summary>
    public List<string> ReflectionMethods { get; set; } = new();

    /// <summary>
    /// Gets or sets the confidence level for this reflection pattern.
    /// </summary>
    public ConfidenceLevel ConfidenceLevel { get; set; } = Models.Enums.ConfidenceLevel.Medium;

    /// <summary>
    /// Validates the reflection pattern according to data model rules.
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
                    if (!IsValidReflectionGlob(Pattern))
                    {
                        errors.Add($"Pattern is not a valid reflection glob pattern: {Pattern}");
                    }
                    break;
                case PatternType.Exact:
                    if (!IsValidReflectionPattern(Pattern))
                    {
                        errors.Add($"Pattern is not a valid reflection pattern: {Pattern}");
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

        // Validate ReflectionMethods
        var validReflectionMethods = new[]
        {
            "GetType", "GetMethod", "GetProperty", "GetField", "GetConstructor",
            "Invoke", "CreateInstance", "Assembly.LoadFrom", "Assembly.LoadFile",
            "Activator.CreateInstance", "MethodInfo.Invoke", "PropertyInfo.GetValue",
            "PropertyInfo.SetValue", "FieldInfo.GetValue", "FieldInfo.SetValue"
        };

        foreach (var method in ReflectionMethods)
        {
            if (string.IsNullOrWhiteSpace(method))
            {
                errors.Add("ReflectionMethods cannot contain empty strings");
            }
            else if (!validReflectionMethods.Contains(method))
            {
                errors.Add($"Unknown reflection method: {method}");
            }
        }

        // Validate ConfidenceLevel
        if (!Enum.IsDefined(typeof(Models.Enums.ConfidenceLevel), ConfidenceLevel))
        {
            errors.Add($"Invalid ConfidenceLevel: {ConfidenceLevel}");
        }

        return errors;
    }

    /// <summary>
    /// Gets whether the reflection pattern is valid.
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
    /// Checks if a string is a valid reflection glob pattern.
    /// </summary>
    private static bool IsValidReflectionGlob(string pattern)
    {
        if (string.IsNullOrWhiteSpace(pattern))
            return false;

        // Reflection glob patterns can use *, ? for matching type names, method names, etc.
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
    /// Checks if a string is a valid reflection pattern.
    /// </summary>
    private static bool IsValidReflectionPattern(string pattern)
    {
        if (string.IsNullOrWhiteSpace(pattern))
            return false;

        // Can be a type name, method name, or full reflection expression
        // Basic validation for now
        return pattern.All(c => char.IsLetterOrDigit(c) || c == '_' || c == '.' || c == '`' || c == '(' || c == ')');
    }
}