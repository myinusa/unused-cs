namespace UnusedCodeAnalyzer.Core.Models.Analysis;

/// <summary>
/// Represents a location where a symbol is referenced.
/// </summary>
public class ReferenceLocation
{
    /// <summary>
    /// Gets or sets the file path where the reference is located.
    /// </summary>
    public string FilePath { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the line number of the reference (1-based).
    /// </summary>
    public int LineNumber { get; set; }

    /// <summary>
    /// Gets or sets the column number of the reference (1-based).
    /// </summary>
    public int ColumnNumber { get; set; }

    /// <summary>
    /// Gets or sets the text of the reference.
    /// </summary>
    public string Text { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the project name where the reference is located.
    /// </summary>
    public string ProjectName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the type of reference.
    /// </summary>
    public ReferenceType ReferenceType { get; set; }

    /// <summary>
    /// Gets or sets the context of the reference (surrounding code).
    /// </summary>
    public string Context { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets additional metadata about the reference.
    /// </summary>
    public Dictionary<string, object> Metadata { get; set; } = new();

    /// <summary>
    /// Gets or sets whether this is the definition location of the symbol.
    /// </summary>
    public bool IsDefinition { get; set; }

    /// <summary>
    /// Gets or sets whether this reference is in generated code.
    /// </summary>
    public bool IsGeneratedCode { get; set; }

    /// <summary>
    /// Gets or sets whether this reference is in test code.
    /// </summary>
    public bool IsTestCode { get; set; }

    /// <summary>
    /// Validates the reference location.
    /// </summary>
    /// <returns>A list of validation errors, empty if valid.</returns>
    public List<string> Validate()
    {
        var errors = new List<string>();

        // FilePath must not be empty
        if (string.IsNullOrWhiteSpace(FilePath))
        {
            errors.Add("FilePath cannot be null or empty");
        }

        // LineNumber must be positive
        if (LineNumber <= 0)
        {
            errors.Add($"LineNumber must be positive: {LineNumber}");
        }

        // ColumnNumber must be positive
        if (ColumnNumber <= 0)
        {
            errors.Add($"ColumnNumber must be positive: {ColumnNumber}");
        }

        // ReferenceType must be valid ReferenceType enum value
        if (!Enum.IsDefined(typeof(ReferenceType), ReferenceType))
        {
            errors.Add($"ReferenceType must be a valid ReferenceType value: {ReferenceType}");
        }

        // ProjectName must not be empty
        if (string.IsNullOrWhiteSpace(ProjectName))
        {
            errors.Add("ProjectName cannot be null or empty");
        }

        // Context must not be null
        if (Context == null)
        {
            errors.Add("Context cannot be null");
        }

        // Metadata dictionary must not be null
        if (Metadata == null)
        {
            errors.Add("Metadata cannot be null");
        }

        // Text must not be null
        if (Text == null)
        {
            errors.Add("Text cannot be null");
        }

        return errors;
    }

    /// <summary>
    /// Gets whether the reference location is valid.
    /// </summary>
    public bool IsValid => !Validate().Any();

    /// <summary>
    /// Adds metadata to the reference location.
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

    /// <summary>
    /// Gets a string representation of the reference location.
    /// </summary>
    /// <returns>String representation.</returns>
    public override string ToString()
    {
        return $"{FilePath}:{LineNumber},{ColumnNumber} ({ReferenceType})";
    }
}

/// <summary>
/// Represents the type of symbol reference.
/// </summary>
public enum ReferenceType
{
    /// <summary>
    /// Direct code reference.
    /// </summary>
    Direct,

    /// <summary>
    /// Reference through reflection.
    /// </summary>
    Reflection,

    /// <summary>
    /// Reference through dependency injection.
    /// </summary>
    DependencyInjection,

    /// <summary>
    /// Reference through serialization.
    /// </summary>
    Serialization,

    /// <summary>
    /// Reference in test code.
    /// </summary>
    Test,

    /// <summary>
    /// Reference in generated code.
    /// </summary>
    Generated,

    /// <summary>
    /// Reference through configuration.
    /// </summary>
    Configuration,

    /// <summary>
    /// Unknown reference type.
    /// </summary>
    Unknown
}