namespace UnusedCodeAnalyzer.Core.Models.Enums;

/// <summary>
/// Represents the confidence level that a symbol is truly unused.
/// </summary>
public enum ConfidenceLevel
{
    /// <summary>
    /// Definitely unused, no edge cases or dynamic usage detected
    /// </summary>
    High,

    /// <summary>
    /// Likely unused, but may have dynamic usage that wasn't detected
    /// </summary>
    Medium,

    /// <summary>
    /// Possibly unused, needs manual verification due to potential dynamic access
    /// </summary>
    Low
}