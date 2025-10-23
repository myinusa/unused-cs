namespace UnusedCodeAnalyzer.Core.Models.Enums;

/// <summary>
/// Represents the category of a source file.
/// </summary>
public enum FileCategory
{
    /// <summary>
    /// Regular source code file
    /// </summary>
    Code,

    /// <summary>
    /// Auto-generated code file
    /// </summary>
    Generated,

    /// <summary>
    /// Test file
    /// </summary>
    Test,

    /// <summary>
    /// Configuration and setup file
    /// </summary>
    Configuration,

    /// <summary>
    /// Documentation file
    /// </summary>
    Documentation,

    /// <summary>
    /// External or third-party code
    /// </summary>
    External
}