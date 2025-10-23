using UnusedCodeAnalyzer.Core.Models.Enums;

namespace UnusedCodeAnalyzer.Core.Models.Analysis;

/// <summary>
/// Represents an unused symbol found during analysis.
/// </summary>
public class UnusedSymbol
{
    /// <summary>
    /// Gets or sets the name of the symbol.
    /// </summary>
    public string SymbolName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the fully qualified name of the symbol.
    /// </summary>
    public string FullyQualifiedName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the kind of symbol.
    /// </summary>
    public SymbolKind Kind { get; set; }

    /// <summary>
    /// Gets or sets the accessibility of the symbol.
    /// </summary>
    public Accessibility Accessibility { get; set; }

    /// <summary>
    /// Gets or sets the containing type of the symbol.
    /// </summary>
    public string ContainingType { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the file path where the symbol is defined.
    /// </summary>
    public string FilePath { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the line number where the symbol is defined.
    /// </summary>
    public int LineNumber { get; set; }

    /// <summary>
    /// Gets or sets the column number where the symbol is defined.
    /// </summary>
    public int ColumnNumber { get; set; }

    /// <summary>
    /// Gets or sets the list of attributes applied to the symbol.
    /// </summary>
    public List<string> Attributes { get; set; } = new();

    /// <summary>
    /// Gets or sets the reason why the symbol is considered unused.
    /// </summary>
    public SymbolReason Reason { get; set; }

    /// <summary>
    /// Gets or sets the confidence level that the symbol is truly unused.
    /// </summary>
    public ConfidenceLevel Confidence { get; set; }

    /// <summary>
    /// Validates the unused symbol according to data model rules.
    /// </summary>
    /// <returns>A list of validation errors, empty if valid.</returns>
    public List<string> Validate()
    {
        var errors = new List<string>();

        // SymbolName must be non-empty
        if (string.IsNullOrWhiteSpace(SymbolName))
        {
            errors.Add("SymbolName cannot be null or empty");
        }

        // FullyQualifiedName must be valid C# identifier format
        if (string.IsNullOrWhiteSpace(FullyQualifiedName))
        {
            errors.Add("FullyQualifiedName cannot be null or empty");
        }
        else if (!IsValidCSharpIdentifier(FullyQualifiedName))
        {
            errors.Add($"FullyQualifiedName is not a valid C# identifier: {FullyQualifiedName}");
        }

        // FilePath must exist within project
        if (string.IsNullOrWhiteSpace(FilePath))
        {
            errors.Add("FilePath cannot be null or empty");
        }
        else if (!File.Exists(FilePath))
        {
            errors.Add($"FilePath does not exist: {FilePath}");
        }

        // LineNumber and ColumnNumber must be positive
        if (LineNumber <= 0)
        {
            errors.Add($"LineNumber must be positive: {LineNumber}");
        }

        if (ColumnNumber < 0)
        {
            errors.Add($"ColumnNumber must be non-negative: {ColumnNumber}");
        }

        // Kind must be valid SymbolKind enum value
        if (!Enum.IsDefined(typeof(SymbolKind), Kind))
        {
            errors.Add($"Kind must be a valid SymbolKind value: {Kind}");
        }

        // Accessibility must be valid Accessibility enum value
        if (!Enum.IsDefined(typeof(Accessibility), Accessibility))
        {
            errors.Add($"Accessibility must be a valid Accessibility value: {Accessibility}");
        }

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

        return errors;
    }

    /// <summary>
    /// Gets whether the unused symbol is valid.
    /// </summary>
    public bool IsValid => !Validate().Any();

    /// <summary>
    /// Checks if a string is a valid C# identifier or fully qualified name.
    /// </summary>
    private static bool IsValidCSharpIdentifier(string identifier)
    {
        // Basic validation for C# identifiers and fully qualified names
        if (string.IsNullOrWhiteSpace(identifier))
            return false;

        // Allow for fully qualified names with dots
        return identifier.Split('.').All(part =>
            !string.IsNullOrWhiteSpace(part) &&
            char.IsLetter(part[0]) &&
            part.All(c => char.IsLetterOrDigit(c) || c == '_' || c == '`'));
    }
}