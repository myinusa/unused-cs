using UnusedCodeAnalyzer.Core.Models.Enums;

namespace UnusedCodeAnalyzer.Core.Models.Configuration;

/// <summary>
/// Represents the complete configuration for analysis operations.
/// </summary>
public class AnalysisConfiguration
{
    /// <summary>
    /// Gets or sets the ignore rules configuration.
    /// </summary>
    public IgnoreConfiguration IgnoreRules { get; set; } = new();

    /// <summary>
    /// Gets or sets the analysis options.
    /// </summary>
    public AnalysisOptions Options { get; set; } = new();

    /// <summary>
    /// Gets or sets the output configuration.
    /// </summary>
    public OutputConfiguration Output { get; set; } = new();

    /// <summary>
    /// Gets or sets the performance configuration.
    /// </summary>
    public PerformanceConfiguration Performance { get; set; } = new();

    
    /// <summary>
    /// Validates the analysis configuration according to data model rules.
    /// </summary>
    /// <returns>A list of validation errors, empty if valid.</returns>
    public List<string> Validate()
    {
        var errors = new List<string>();

        // All nested configurations must be valid
        if (IgnoreRules == null)
        {
            errors.Add("IgnoreRules cannot be null");
        }
        else
        {
            var ignoreErrors = IgnoreRules.Validate();
            errors.AddRange(ignoreErrors.Select(e => $"IgnoreRules.{e}"));
        }

        if (Options == null)
        {
            errors.Add("Options cannot be null");
        }
        else
        {
            var optionErrors = Options.Validate();
            errors.AddRange(optionErrors.Select(e => $"Options.{e}"));
        }

        if (Output == null)
        {
            errors.Add("Output cannot be null");
        }
        else
        {
            var outputErrors = Output.Validate();
            errors.AddRange(outputErrors.Select(e => $"Output.{e}"));
        }

        if (Performance == null)
        {
            errors.Add("Performance cannot be null");
        }
        else
        {
            var performanceErrors = Performance.Validate();
            errors.AddRange(performanceErrors.Select(e => $"Performance.{e}"));
        }

        
        // Options must not conflict with each other
        if (Options != null)
        {
            // Check for contradictory options
            if (Options.IncludeTests && Options.ExcludeTestProjects)
            {
                errors.Add("Cannot have both IncludeTests and ExcludeTestProjects set to true");
            }

            if (Options.AnalyzeGeneratedCode && Options.ExcludeGeneratedCode)
            {
                errors.Add("Cannot have both AnalyzeGeneratedCode and ExcludeGeneratedCode set to true");
            }

            // Check for reasonable limits
            if (Options.MaxFileSizeBytes <= 0)
            {
                errors.Add("MaxFileSizeBytes must be positive");
            }

            if (Options.MaxLinesPerFile <= 0)
            {
                errors.Add("MaxLinesPerFile must be positive");
            }
        }

        return errors;
    }

    /// <summary>
    /// Gets whether the analysis configuration is valid.
    /// </summary>
    public bool IsValid => !Validate().Any();

    /// <summary>
    /// Creates a default configuration for typical analysis scenarios.
    /// </summary>
    public static AnalysisConfiguration Default => new()
    {
        IgnoreRules = IgnoreConfiguration.Default,
        Options = AnalysisOptions.Default,
        Output = OutputConfiguration.Default,
        Performance = PerformanceConfiguration.Default
    };
}