using System.Globalization;

namespace UnusedCodeAnalyzer.Core.Models.Configuration;

/// <summary>
/// Represents options for CSV serialization.
/// </summary>
public class CsvSerializationOptions
{
    /// <summary>
    /// Gets or sets the delimiter character.
    /// </summary>
    public char Delimiter { get; set; } = ',';

    /// <summary>
    /// Gets or sets whether to include headers in the CSV output.
    /// </summary>
    public bool IncludeHeaders { get; set; } = true;

    /// <summary>
    /// Gets or sets whether to quote all fields.
    /// </summary>
    public bool QuoteAllFields { get; set; } = false;

    /// <summary>
    /// Gets or sets the quote character.
    /// </summary>
    public char QuoteCharacter { get; set; } = '"';

    /// <summary>
    /// Gets or sets the culture to use for formatting.
    /// </summary>
    public string CultureName { get; set; } = CultureInfo.InvariantCulture.Name;

    /// <summary>
    /// Gets or sets the date/time format string.
    /// </summary>
    public string DateTimeFormat { get; set; } = "yyyy-MM-dd HH:mm:ss";

    /// <summary>
    /// Gets or sets whether to include metadata columns.
    /// </summary>
    public bool IncludeMetadata { get; set; } = false;

    /// <summary>
    /// Gets or sets the number of decimal places for numeric values.
    /// </summary>
    public int NumericDecimalPlaces { get; set; } = 2;

    /// <summary>
    /// Validates the CSV serialization options.
    /// </summary>
    /// <returns>A list of validation errors, empty if valid.</returns>
    public List<string> Validate()
    {
        var errors = new List<string>();

        // Delimiter validation
        if (Delimiter == '\0' || char.IsControl(Delimiter))
        {
            errors.Add("Delimiter must be a printable character");
        }

        // QuoteCharacter validation
        if (QuoteCharacter == '\0' || char.IsControl(QuoteCharacter))
        {
            errors.Add("QuoteCharacter must be a printable character");
        }

        // Delimiter and QuoteCharacter must be different
        if (Delimiter == QuoteCharacter)
        {
            errors.Add("Delimiter and QuoteCharacter must be different characters");
        }

        // Culture validation
        try
        {
            _ = new CultureInfo(CultureName);
        }
        catch (CultureNotFoundException)
        {
            errors.Add($"Invalid culture name: {CultureName}");
        }

        // DateTimeFormat validation
        try
        {
            DateTime.Now.ToString(DateTimeFormat);
        }
        catch (FormatException)
        {
            errors.Add($"Invalid DateTimeFormat: {DateTimeFormat}");
        }

        // NumericDecimalPlaces validation
        if (NumericDecimalPlaces < 0)
        {
            errors.Add("NumericDecimalPlaces must be non-negative");
        }

        if (NumericDecimalPlaces > 10)
        {
            errors.Add("NumericDecimalPlaces should not exceed 10 for practical reasons");
        }

        return errors;
    }

    /// <summary>
    /// Gets whether the CSV serialization options are valid.
    /// </summary>
    public bool IsValid => !Validate().Any();

    /// <summary>
    /// Gets the culture to use for formatting.
    /// </summary>
    public CultureInfo Culture => new(CultureName);

    /// <summary>
    /// Creates a default CSV serialization options.
    /// </summary>
    public static CsvSerializationOptions Default => new()
    {
        Delimiter = ',',
        IncludeHeaders = true,
        QuoteAllFields = false,
        QuoteCharacter = '"',
        CultureName = CultureInfo.InvariantCulture.Name,
        DateTimeFormat = "yyyy-MM-dd HH:mm:ss",
        IncludeMetadata = false,
        NumericDecimalPlaces = 2
    };
}