using UnusedCodeAnalyzer.Core.Models.Configuration;

namespace UnusedCodeAnalyzer.Core.Models.Analysis;

/// <summary>
/// Represents the analysis results for an entire solution.
/// </summary>
public class SolutionAnalysis
{
    /// <summary>
    /// Gets or sets the path to the solution file.
    /// </summary>
    public string SolutionPath { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the name of the solution.
    /// </summary>
    public string SolutionName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets when the analysis was performed.
    /// </summary>
    public DateTime AnalysisTime { get; set; }

    /// <summary>
    /// Gets or sets the duration of the analysis.
    /// </summary>
    public TimeSpan AnalysisDuration { get; set; }

    /// <summary>
    /// Gets or sets the configuration used for the analysis.
    /// </summary>
    public AnalysisConfiguration Configuration { get; set; } = new();

    /// <summary>
    /// Gets or sets the list of project analyses.
    /// </summary>
    public List<ProjectAnalysis> Projects { get; set; } = new();

    /// <summary>
    /// Gets or sets the analysis statistics.
    /// </summary>
    public AnalysisStatistics Statistics { get; set; } = new();

    /// <summary>
    /// Gets or sets any warnings generated during analysis.
    /// </summary>
    public List<AnalysisWarning> Warnings { get; set; } = new();

    /// <summary>
    /// Validates the solution analysis according to data model rules.
    /// </summary>
    /// <returns>A list of validation errors, empty if valid.</returns>
    public List<string> Validate()
    {
        var errors = new List<string>();

        // SolutionPath must exist and be a valid .sln file
        if (string.IsNullOrWhiteSpace(SolutionPath))
        {
            errors.Add("SolutionPath cannot be null or empty");
        }
        else if (!File.Exists(SolutionPath))
        {
            errors.Add($"SolutionPath does not exist: {SolutionPath}");
        }
        else if (!SolutionPath.EndsWith(".sln", StringComparison.OrdinalIgnoreCase))
        {
            errors.Add($"SolutionPath must be a .sln file: {SolutionPath}");
        }

        // SolutionName must be non-empty
        if (string.IsNullOrWhiteSpace(SolutionName))
        {
            errors.Add("SolutionName cannot be null or empty");
        }

        // Projects list must not be empty
        if (!Projects.Any())
        {
            errors.Add("Projects list cannot be empty");
        }

        // Configuration must be valid
        var configErrors = Configuration.Validate();
        errors.AddRange(configErrors);

        // Validate each project
        foreach (var project in Projects)
        {
            var projectErrors = project.Validate();
            errors.AddRange(projectErrors.Select(e => $"Project {project.ProjectName}: {e}"));
        }

        return errors;
    }

    /// <summary>
    /// Gets whether the solution analysis is valid.
    /// </summary>
    public bool IsValid => !Validate().Any();
}