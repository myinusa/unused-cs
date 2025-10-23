namespace UnusedCodeAnalyzer.Core.Models.Configuration;

/// <summary>
/// Interface for pattern-based configuration objects.
/// </summary>
public interface IPattern
{
    /// <summary>
    /// Gets or sets the pattern string.
    /// </summary>
    string Pattern { get; set; }

    /// <summary>
    /// Gets or sets the type of pattern.
    /// </summary>
    Models.Enums.PatternType Type { get; set; }

    /// <summary>
    /// Gets or sets whether this pattern should include or exclude matching items.
    /// </summary>
    bool Include { get; set; }

    /// <summary>
    /// Validates the pattern.
    /// </summary>
    /// <returns>A list of validation errors, empty if valid.</returns>
    List<string> Validate();

    /// <summary>
    /// Gets whether the pattern is valid.
    /// </summary>
    bool IsValid { get; }
}