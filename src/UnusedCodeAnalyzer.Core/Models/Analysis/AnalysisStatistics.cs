namespace UnusedCodeAnalyzer.Core.Models.Analysis;

/// <summary>
/// Represents statistics for solution-level analysis.
/// </summary>
public class AnalysisStatistics
{
    /// <summary>
    /// Gets or sets the total number of projects analyzed.
    /// </summary>
    public int TotalProjects { get; set; }

    /// <summary>
    /// Gets or sets the total number of files analyzed.
    /// </summary>
    public int TotalFiles { get; set; }

    /// <summary>
    /// Gets or sets the total number of symbols analyzed.
    /// </summary>
    public int TotalSymbols { get; set; }

    /// <summary>
    /// Gets or sets the number of unused files found.
    /// </summary>
    public int UnusedFiles { get; set; }

    /// <summary>
    /// Gets or sets the number of unused symbols found.
    /// </summary>
    public int UnusedSymbols { get; set; }

    /// <summary>
    /// Gets or sets the number of excluded files.
    /// </summary>
    public int ExcludedFiles { get; set; }

    /// <summary>
    /// Gets or sets the number of excluded symbols.
    /// </summary>
    public int ExcludedSymbols { get; set; }

    /// <summary>
    /// Gets or sets the total analysis time.
    /// </summary>
    public TimeSpan TotalAnalysisTime { get; set; }

    /// <summary>
    /// Gets or sets the analysis time per project.
    /// </summary>
    public Dictionary<string, TimeSpan> ProjectAnalysisTimes { get; set; } = new();

    /// <summary>
    /// Gets or sets the performance metrics.
    /// </summary>
    public PerformanceMetrics Performance { get; set; } = new();

    /// <summary>
    /// Validates the analysis statistics according to data model rules.
    /// </summary>
    /// <returns>A list of validation errors, empty if valid.</returns>
    public List<string> Validate()
    {
        var errors = new List<string>();

        // All counts must be non-negative
        if (TotalProjects < 0)
        {
            errors.Add($"TotalProjects must be non-negative: {TotalProjects}");
        }

        if (TotalFiles < 0)
        {
            errors.Add($"TotalFiles must be non-negative: {TotalFiles}");
        }

        if (TotalSymbols < 0)
        {
            errors.Add($"TotalSymbols must be non-negative: {TotalSymbols}");
        }

        if (UnusedFiles < 0)
        {
            errors.Add($"UnusedFiles must be non-negative: {UnusedFiles}");
        }

        if (UnusedSymbols < 0)
        {
            errors.Add($"UnusedSymbols must be non-negative: {UnusedSymbols}");
        }

        if (ExcludedFiles < 0)
        {
            errors.Add($"ExcludedFiles must be non-negative: {ExcludedFiles}");
        }

        if (ExcludedSymbols < 0)
        {
            errors.Add($"ExcludedSymbols must be non-negative: {ExcludedSymbols}");
        }

        // UnusedFiles <= TotalFiles
        if (UnusedFiles > TotalFiles)
        {
            errors.Add($"UnusedFiles ({UnusedFiles}) cannot be greater than TotalFiles ({TotalFiles})");
        }

        // UnusedSymbols <= TotalSymbols
        if (UnusedSymbols > TotalSymbols)
        {
            errors.Add($"UnusedSymbols ({UnusedSymbols}) cannot be greater than TotalSymbols ({TotalSymbols})");
        }

        // ProjectAnalysisTimes must have entry for each project
        if (TotalProjects > 0 && ProjectAnalysisTimes.Count != TotalProjects)
        {
            errors.Add($"ProjectAnalysisTimes count ({ProjectAnalysisTimes.Count}) must match TotalProjects ({TotalProjects})");
        }

        // Validate project analysis times
        foreach (var (projectName, analysisTime) in ProjectAnalysisTimes)
        {
            if (string.IsNullOrWhiteSpace(projectName))
            {
                errors.Add("ProjectAnalysisTimes contains empty project name");
            }

            if (analysisTime < TimeSpan.Zero)
            {
                errors.Add($"Analysis time for project {projectName} must be non-negative: {analysisTime}");
            }
        }

        // Validate performance metrics
        var performanceErrors = Performance.Validate();
        errors.AddRange(performanceErrors.Select(e => $"Performance.{e}"));

        return errors;
    }

    /// <summary>
    /// Gets whether the analysis statistics are valid.
    /// </summary>
    public bool IsValid => !Validate().Any();

    /// <summary>
    /// Gets the percentage of files that are unused.
    /// </summary>
    public double UnusedFilesPercentage => TotalFiles > 0 ? (double)UnusedFiles / TotalFiles * 100 : 0;

    /// <summary>
    /// Gets the percentage of symbols that are unused.
    /// </summary>
    public double UnusedSymbolsPercentage => TotalSymbols > 0 ? (double)UnusedSymbols / TotalSymbols * 100 : 0;
}