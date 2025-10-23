using System.Collections.Generic;
using System.Linq;

namespace UnusedCodeAnalyzer.Core.Models.Analysis;

/// <summary>
/// Represents the primary declaration location for a symbol.
/// </summary>
public sealed class SymbolLocation
{
    /// <summary>
    /// Gets or sets the file path that contains the symbol declaration.
    /// </summary>
    public string FilePath { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the (1-based) line number for the declaration.
    /// </summary>
    public int LineNumber { get; set; }

    /// <summary>
    /// Gets or sets the (1-based) column number for the declaration.
    /// </summary>
    public int ColumnNumber { get; set; }

    /// <summary>
    /// Gets or sets the project that owns the symbol.
    /// </summary>
    public string ProjectName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the document name where the symbol resides.
    /// </summary>
    public string DocumentName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the display name for the symbol.
    /// </summary>
    public string SymbolDisplayName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets arbitrary metadata associated with the location.
    /// </summary>
    public Dictionary<string, object> Metadata { get; set; } = new();

    /// <summary>
    /// Validates the symbol location.
    /// </summary>
    /// <returns>A list of validation errors. The list is empty when the location is valid.</returns>
    public List<string> Validate()
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(FilePath))
        {
            errors.Add("FilePath cannot be null or empty.");
        }

        if (LineNumber <= 0)
        {
            errors.Add($"LineNumber must be positive: {LineNumber}");
        }

        if (ColumnNumber <= 0)
        {
            errors.Add($"ColumnNumber must be positive: {ColumnNumber}");
        }

        if (string.IsNullOrWhiteSpace(ProjectName))
        {
            errors.Add("ProjectName cannot be null or empty.");
        }

        if (DocumentName == null)
        {
            errors.Add("DocumentName cannot be null.");
        }

        if (SymbolDisplayName == null)
        {
            errors.Add("SymbolDisplayName cannot be null.");
        }

        if (Metadata == null)
        {
            errors.Add("Metadata dictionary cannot be null.");
        }

        return errors;
    }

    /// <summary>
    /// Gets a value indicating whether this location is valid.
    /// </summary>
    public bool IsValid => !Validate().Any();

    /// <summary>
    /// Adds metadata for the symbol location.
    /// </summary>
    /// <param name="key">Metadata key.</param>
    /// <param name="value">Metadata value.</param>
    public void AddMetadata(string key, object value)
    {
        if (!string.IsNullOrWhiteSpace(key))
        {
            Metadata[key] = value;
        }
    }

    /// <inheritdoc />
    public override string ToString()
    {
        return $"{FilePath}:{LineNumber},{ColumnNumber}";
    }
}
