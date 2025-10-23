namespace UnusedCodeAnalyzer.Core.Models.Enums;

/// <summary>
/// Represents the severity level of analysis warnings.
/// </summary>
public enum WarningSeverity
{
    /// <summary>
    /// Informational message
    /// </summary>
    Info,

    /// <summary>
    /// Potential issue that should be reviewed
    /// </summary>
    Warning,

    /// <summary>
    /// Serious issue that may affect analysis accuracy
    /// </summary>
    Error,

    /// <summary>
    /// Critical issue that prevents analysis completion
    /// </summary>
    Critical
}