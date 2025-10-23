using UnusedCodeAnalyzer.Core.Models.Enums;

namespace UnusedCodeAnalyzer.Core.Models.Configuration;

/// <summary>
/// Represents configuration for output formats and reporting.
/// </summary>
public class OutputConfiguration
{
    /// <summary>
    /// Gets or sets the primary output format.
    /// </summary>
    public OutputFormat PrimaryFormat { get; set; } = OutputFormat.Console;

    /// <summary>
    /// Gets or sets the list of additional output formats.
    /// </summary>
    public List<OutputFormat> AdditionalFormats { get; set; } = new();

    /// <summary>
    /// Gets or sets the output file path for non-console formats.
    /// </summary>
    public string? OutputFilePath { get; set; }

    /// <summary>
    /// Gets or sets whether to include statistics in the output.
    /// </summary>
    public bool IncludeStatistics { get; set; } = true;

    /// <summary>
    /// Gets or sets whether to include warnings in the output.
    /// </summary>
    public bool IncludeWarnings { get; set; } = true;

    /// <summary>
    /// Gets or sets whether to include detailed analysis information.
    /// </summary>
    public bool IncludeDetails { get; set; } = true;

    /// <summary>
    /// Gets or sets whether to group results by project.
    /// </summary>
    public bool GroupByProject { get; set; } = true;

    /// <summary>
    /// Gets or sets whether to group results by file.
    /// </summary>
    public bool GroupByFile { get; set; } = false;

    /// <summary>
    /// Gets or sets whether to sort results by confidence level.
    /// </summary>
    public bool SortByConfidence { get; set; } = true;

    /// <summary>
    /// Gets or sets whether to sort results by symbol kind.
    /// </summary>
    public bool SortBySymbolKind { get; set; } = false;

    /// <summary>
    /// Gets or sets whether to show progress during analysis.
    /// </summary>
    public bool ShowProgress { get; set; } = true;

    /// <summary>
    /// Gets or sets whether to use verbose output.
    /// </summary>
    public bool Verbose { get; set; } = false;

    /// <summary>
    /// Gets or sets whether to use quiet mode (minimal output).
    /// </summary>
    public bool Quiet { get; set; } = false;

    /// <summary>
    /// Gets or sets the JSON serialization options.
    /// </summary>
    public JsonSerializationOptions JsonOptions { get; set; } = new();

    /// <summary>
    /// Gets or sets the CSV serialization options.
    /// </summary>
    public CsvSerializationOptions CsvOptions { get; set; } = new();

    /// <summary>
    /// Validates the output configuration according to data model rules.
    /// </summary>
    /// <returns>A list of validation errors, empty if valid.</returns>
    public List<string> Validate()
    {
        var errors = new List<string>();

        // PrimaryFormat must be valid
        if (!Enum.IsDefined(typeof(OutputFormat), PrimaryFormat))
        {
            errors.Add($"PrimaryFormat must be a valid OutputFormat value: {PrimaryFormat}");
        }

        // AdditionalFormats must be valid
        foreach (var format in AdditionalFormats)
        {
            if (!Enum.IsDefined(typeof(OutputFormat), format))
            {
                errors.Add($"AdditionalFormats contains invalid OutputFormat value: {format}");
            }
        }

        // Cannot duplicate formats
        if (AdditionalFormats.Contains(PrimaryFormat))
        {
            errors.Add($"AdditionalFormats should not contain PrimaryFormat: {PrimaryFormat}");
        }

        // OutputFilePath validation
        if (PrimaryFormat != OutputFormat.Console && string.IsNullOrWhiteSpace(OutputFilePath))
        {
            errors.Add("OutputFilePath must be specified for non-console output formats");
        }
        else if (!string.IsNullOrWhiteSpace(OutputFilePath))
        {
            try
            {
                var directory = Path.GetDirectoryName(OutputFilePath);
                if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                {
                    errors.Add($"Output directory does not exist: {directory}");
                }
            }
            catch (Exception ex)
            {
                errors.Add($"Invalid OutputFilePath: {ex.Message}");
            }
        }

        // Logical consistency checks
        if (Verbose && Quiet)
        {
            errors.Add("Cannot have both Verbose and Quiet set to true");
        }

        // Grouping options
        if (!GroupByProject && !GroupByFile)
        {
            errors.Add("At least one of GroupByProject or GroupByFile must be true");
        }

        // Sorting options
        if (!SortByConfidence && !SortBySymbolKind)
        {
            errors.Add("At least one of SortByConfidence or SortBySymbolKind must be true");
        }

        // Validate nested options
        if (JsonOptions == null)
        {
            errors.Add("JsonOptions cannot be null");
        }
        else
        {
            var jsonErrors = JsonOptions.Validate();
            errors.AddRange(jsonErrors.Select(e => $"JsonOptions.{e}"));
        }

        if (CsvOptions == null)
        {
            errors.Add("CsvOptions cannot be null");
        }
        else
        {
            var csvErrors = CsvOptions.Validate();
            errors.AddRange(csvErrors.Select(e => $"CsvOptions.{e}"));
        }

        return errors;
    }

    /// <summary>
    /// Gets whether the output configuration is valid.
    /// </summary>
    public bool IsValid => !Validate().Any();

    /// <summary>
    /// Gets all output formats including primary and additional.
    /// </summary>
    public List<OutputFormat> GetAllFormats()
    {
        var allFormats = new List<OutputFormat> { PrimaryFormat };
        allFormats.AddRange(AdditionalFormats);
        return allFormats;
    }

    /// <summary>
    /// Creates a default output configuration.
    /// </summary>
    public static OutputConfiguration Default => new()
    {
        PrimaryFormat = OutputFormat.Console,
        AdditionalFormats = [],
        IncludeStatistics = true,
        IncludeWarnings = true,
        IncludeDetails = true,
        GroupByProject = true,
        GroupByFile = false,
        SortByConfidence = true,
        SortBySymbolKind = false,
        ShowProgress = true,
        Verbose = false,
        Quiet = false,
        JsonOptions = JsonSerializationOptions.Default,
        CsvOptions = CsvSerializationOptions.Default
    };
}