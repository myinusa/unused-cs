using UnusedCodeAnalyzer.Core.Models.Enums;

namespace UnusedCodeAnalyzer.Core.Models.Analysis;

/// <summary>
/// Represents a warning generated during analysis.
/// </summary>
public class AnalysisWarning
{
    /// <summary>
    /// Gets or sets the warning code.
    /// </summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the warning message.
    /// </summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the severity of the warning.
    /// </summary>
    public WarningSeverity Severity { get; set; }

    /// <summary>
    /// Gets or sets the file path associated with the warning.
    /// </summary>
    public string? FilePath { get; set; }

    /// <summary>
    /// Gets or sets the project name associated with the warning.
    /// </summary>
    public string? ProjectName { get; set; }

    /// <summary>
    /// Gets or sets additional context for the warning.
    /// </summary>
    public Dictionary<string, object> Context { get; set; } = new();

    /// <summary>
    /// Gets or sets when the warning was generated.
    /// </summary>
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Validates the analysis warning according to data model rules.
    /// </summary>
    /// <returns>A list of validation errors, empty if valid.</returns>
    public List<string> Validate()
    {
        var errors = new List<string>();

        // Code must follow established warning code format
        if (string.IsNullOrWhiteSpace(Code))
        {
            errors.Add("Code cannot be null or empty");
        }
        else if (!IsValidWarningCode(Code))
        {
            errors.Add($"Code must follow warning code format (e.g., 'WARN001'): {Code}");
        }

        // Message must be non-empty and descriptive
        if (string.IsNullOrWhiteSpace(Message))
        {
            errors.Add("Message cannot be null or empty");
        }
        else if (Message.Length < 10)
        {
            errors.Add("Message should be descriptive (at least 10 characters)");
        }

        // Severity must be valid WarningSeverity enum value
        if (!Enum.IsDefined(typeof(WarningSeverity), Severity))
        {
            errors.Add($"Severity must be a valid WarningSeverity value: {Severity}");
        }

        // FilePath must exist if provided
        if (!string.IsNullOrWhiteSpace(FilePath) && !File.Exists(FilePath))
        {
            errors.Add($"FilePath does not exist when provided: {FilePath}");
        }

        // ProjectName should not be empty if provided
        if (string.IsNullOrWhiteSpace(ProjectName) && ProjectName != null)
        {
            errors.Add("ProjectName should not be empty when provided");
        }

        return errors;
    }

    /// <summary>
    /// Gets whether the analysis warning is valid.
    /// </summary>
    public bool IsValid => !Validate().Any();

    /// <summary>
    /// Checks if the warning code follows the established format.
    /// </summary>
    private static bool IsValidWarningCode(string code)
    {
        // Warning codes should follow pattern: WARN000, ERROR000, INFO000, CRITICAL000
        var validPrefixes = new[] { "WARN", "ERROR", "INFO", "CRITICAL" };

        foreach (var prefix in validPrefixes)
        {
            if (code.StartsWith(prefix) && code.Length == prefix.Length + 3)
            {
                var numberPart = code.Substring(prefix.Length);
                return numberPart.All(char.IsDigit) && int.TryParse(numberPart, out _);
            }
        }

        return false;
    }

    /// <summary>
    /// Gets a formatted string representation of the warning.
    /// </summary>
    public override string ToString()
    {
        var location = !string.IsNullOrWhiteSpace(FilePath)
            ? $" ({FilePath})"
            : !string.IsNullOrWhiteSpace(ProjectName)
                ? $" ({ProjectName})"
                : string.Empty;

        return $"[{Severity}] {Code}{location}: {Message}";
    }
}