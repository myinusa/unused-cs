namespace UnusedCodeAnalyzer.Core.Models.Enums;

/// <summary>
/// Represents the reason why a file is excluded from analysis.
/// </summary>
public enum ExclusionReason
{
    /// <summary>
    /// File is not excluded
    /// </summary>
    NotExcluded,

    /// <summary>
    /// File matches ignore file pattern
    /// </summary>
    IgnorePattern,

    /// <summary>
    /// File identified as generated code
    /// </summary>
    GeneratedCode,

    /// <summary>
    /// File identified as test file
    /// </summary>
    TestFile,

    /// <summary>
    /// File is configuration-related
    /// </summary>
    ConfigurationFile,

    /// <summary>
    /// File is external or third-party code
    /// </summary>
    ExternalDependency,

    /// <summary>
    /// File manually excluded
    /// </summary>
    ManualExclusion
}