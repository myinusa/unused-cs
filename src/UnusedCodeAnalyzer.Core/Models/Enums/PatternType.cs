namespace UnusedCodeAnalyzer.Core.Models.Enums;

/// <summary>
/// Represents the type of pattern used for matching.
/// </summary>
public enum PatternType
{
    /// <summary>
    /// Glob pattern matching
    /// </summary>
    Glob,

    /// <summary>
    /// Regular expression pattern matching
    /// </summary>
    Regex,

    /// <summary>
    /// Exact string matching
    /// </summary>
    Exact,

    /// <summary>
    /// Wildcard pattern matching
    /// </summary>
    Wildcard
}