namespace UnusedCodeAnalyzer.Core.Models.Enums;

/// <summary>
/// Represents the analysis status of a source file.
/// </summary>
public enum FileAnalysisStatus
{
    /// <summary>
    /// Successfully analyzed
    /// </summary>
    Analyzed,

    /// <summary>
    /// No referenced symbols found in the file
    /// </summary>
    CompletelyUnused,

    /// <summary>
    /// Some symbols used, some unused
    /// </summary>
    PartiallyUsed,

    /// <summary>
    /// File excluded by ignore rules
    /// </summary>
    Excluded,

    /// <summary>
    /// Analysis failed for this file
    /// </summary>
    Error,

    /// <summary>
    /// File skipped for other reasons
    /// </summary>
    Skipped,

    /// <summary>
    /// Analysis is pending for this file
    /// </summary>
    Pending
}