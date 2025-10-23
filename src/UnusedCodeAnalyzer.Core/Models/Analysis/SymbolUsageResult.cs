using UnusedCodeAnalyzer.Core.Models.Enums;

namespace UnusedCodeAnalyzer.Core.Models.Analysis;

/// <summary>
/// Represents the result of analyzing a symbol for usage.
/// </summary>
public class SymbolUsageResult
{
    /// <summary>
    /// Gets or sets whether the symbol is used.
    /// </summary>
    public bool IsUsed { get; set; }

    /// <summary>
    /// Gets or sets the list of reference locations for the symbol.
    /// </summary>
    public List<ReferenceLocation> References { get; set; } = new();

    /// <summary>
    /// Gets or sets the reason why the symbol is considered unused or used.
    /// </summary>
    public SymbolReason Reason { get; set; }

    /// <summary>
    /// Gets or sets the confidence level of the usage analysis.
    /// </summary>
    public ConfidenceLevel Confidence { get; set; }

    /// <summary>
    /// Gets or sets additional notes about the analysis.
    /// </summary>
    public List<string> Notes { get; set; } = new();

    /// <summary>
    /// Gets or sets whether the symbol is dynamically accessed (reflection, DI, serialization).
    /// </summary>
    public bool IsDynamicallyAccessed { get; set; }

    /// <summary>
    /// Gets or sets the dynamic access confidence level.
    /// </summary>
    public ConfidenceLevel DynamicAccessConfidence { get; set; }

    /// <summary>
    /// Gets or sets metadata about the analysis.
    /// </summary>
    public Dictionary<string, object> Metadata { get; set; } = new();

    /// <summary>
    /// Validates the symbol usage result.
    /// </summary>
    /// <returns>A list of validation errors, empty if valid.</returns>
    public List<string> Validate()
    {
        var errors = new List<string>();

        // Reason must be valid SymbolReason enum value
        if (!Enum.IsDefined(typeof(SymbolReason), Reason))
        {
            errors.Add($"Reason must be a valid SymbolReason value: {Reason}");
        }

        // Confidence must be valid ConfidenceLevel enum value
        if (!Enum.IsDefined(typeof(ConfidenceLevel), Confidence))
        {
            errors.Add($"Confidence must be a valid ConfidenceLevel value: {Confidence}");
        }

        // DynamicAccessConfidence must be valid ConfidenceLevel enum value
        if (!Enum.IsDefined(typeof(ConfidenceLevel), DynamicAccessConfidence))
        {
            errors.Add($"DynamicAccessConfidence must be a valid ConfidenceLevel value: {DynamicAccessConfidence}");
        }

        // References list must not be null
        if (References == null)
        {
            errors.Add("References cannot be null");
        }

        // Notes list must not be null
        if (Notes == null)
        {
            errors.Add("Notes cannot be null");
        }

        // Metadata dictionary must not be null
        if (Metadata == null)
        {
            errors.Add("Metadata cannot be null");
        }

        // If symbol is marked as used, there should be references
        if (IsUsed && !References.Any())
        {
            errors.Add("Symbol marked as used but no references found");
        }

        // If symbol is marked as dynamically accessed, confidence should be appropriate
        if (IsDynamicallyAccessed && DynamicAccessConfidence == ConfidenceLevel.High && !IsUsed)
        {
            errors.Add("Symbol marked as dynamically accessed with high confidence but not used");
        }

        return errors;
    }

    /// <summary>
    /// Gets whether the symbol usage result is valid.
    /// </summary>
    public bool IsValid => !Validate().Any();

    /// <summary>
    /// Adds a note to the analysis result.
    /// </summary>
    /// <param name="note">The note to add.</param>
    public void AddNote(string note)
    {
        if (!string.IsNullOrWhiteSpace(note))
        {
            Notes.Add(note);
        }
    }

    /// <summary>
    /// Adds metadata to the analysis result.
    /// </summary>
    /// <param name="key">The metadata key.</param>
    /// <param name="value">The metadata value.</param>
    public void AddMetadata(string key, object value)
    {
        if (!string.IsNullOrWhiteSpace(key))
        {
            Metadata[key] = value;
        }
    }
}