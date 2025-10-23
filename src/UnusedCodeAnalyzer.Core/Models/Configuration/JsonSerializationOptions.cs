using System.Text.Json;

namespace UnusedCodeAnalyzer.Core.Models.Configuration;

/// <summary>
/// Represents options for JSON serialization.
/// </summary>
public class JsonSerializationOptions
{
    /// <summary>
    /// Gets or sets whether to write indented JSON.
    /// </summary>
    public bool WriteIndented { get; set; } = true;

    /// <summary>
    /// Gets or sets whether to ignore null values.
    /// </summary>
    public bool IgnoreNullValues { get; set; } = true;

    /// <summary>
    /// Gets or sets whether to use camel case for property names.
    /// </summary>
    public bool UseCamelCase { get; set; } = false;

    /// <summary>
    /// Gets or sets whether to include metadata in the output.
    /// </summary>
    public bool IncludeMetadata { get; set; } = true;

    /// <summary>
    /// Gets or sets the maximum depth for JSON serialization.
    /// </summary>
    public int MaxDepth { get; set; } = 64;

    /// <summary>
    /// Gets or sets whether to convert enum values to strings.
    /// </summary>
    public bool ConvertEnumsToStrings { get; set; } = true;

    /// <summary>
    /// Validates the JSON serialization options.
    /// </summary>
    /// <returns>A list of validation errors, empty if valid.</returns>
    public List<string> Validate()
    {
        var errors = new List<string>();

        // MaxDepth must be positive
        if (MaxDepth <= 0)
        {
            errors.Add("MaxDepth must be positive");
        }

        // MaxDepth should be reasonable
        if (MaxDepth > 1000)
        {
            errors.Add("MaxDepth should not exceed 1000 for performance reasons");
        }

        return errors;
    }

    /// <summary>
    /// Gets whether the JSON serialization options are valid.
    /// </summary>
    public bool IsValid => !Validate().Any();

    /// <summary>
    /// Converts these options to System.Text.Json.JsonSerializerOptions.
    /// </summary>
    public JsonSerializerOptions ToSystemOptions()
    {
        var options = new JsonSerializerOptions();

        if (WriteIndented)
        {
            options.WriteIndented = true;
        }

        if (IgnoreNullValues)
        {
            options.DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull;
        }

        if (UseCamelCase)
        {
            options.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        }

        if (ConvertEnumsToStrings)
        {
            options.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
        }

        options.MaxDepth = MaxDepth;

        return options;
    }

    /// <summary>
    /// Creates a default JSON serialization options.
    /// </summary>
    public static JsonSerializationOptions Default => new()
    {
        WriteIndented = true,
        IgnoreNullValues = true,
        UseCamelCase = false,
        IncludeMetadata = true,
        MaxDepth = 64,
        ConvertEnumsToStrings = true
    };
}