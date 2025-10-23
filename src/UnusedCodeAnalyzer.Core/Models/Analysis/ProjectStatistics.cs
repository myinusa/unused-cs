namespace UnusedCodeAnalyzer.Core.Models.Analysis;

/// <summary>
/// Represents statistics for project-level analysis.
/// </summary>
public class ProjectStatistics
{
    /// <summary>
    /// Gets or sets the total number of source files in the project.
    /// </summary>
    public int TotalSourceFiles { get; set; }

    /// <summary>
    /// Gets or sets the total number of symbols in the project.
    /// </summary>
    public int TotalSymbols { get; set; }

    /// <summary>
    /// Gets or sets the number of unused symbols in the project.
    /// </summary>
    public int UnusedSymbols { get; set; }

    /// <summary>
    /// Gets or sets the number of unused files in the project.
    /// </summary>
    public int UnusedFiles { get; set; }

    /// <summary>
    /// Gets or sets the number of analyzed files in the project.
    /// </summary>
    public int AnalyzedFiles { get; set; }

    /// <summary>
    /// Gets or sets the number of excluded files in the project.
    /// </summary>
    public int ExcludedFiles { get; set; }

    /// <summary>
    /// Gets or sets the analysis time for this project.
    /// </summary>
    public TimeSpan AnalysisTime { get; set; }

    /// <summary>
    /// Gets or sets the number of excluded symbols in the project.
    /// </summary>
    public int ExcludedSymbols { get; set; }

    /// <summary>
    /// Validates the project statistics.
    /// </summary>
    /// <returns>A list of validation errors, empty if valid.</returns>
    public List<string> Validate()
    {
        var errors = new List<string>();

        // All counts must be non-negative
        if (TotalSourceFiles < 0)
        {
            errors.Add($"TotalSourceFiles must be non-negative: {TotalSourceFiles}");
        }

        if (TotalSymbols < 0)
        {
            errors.Add($"TotalSymbols must be non-negative: {TotalSymbols}");
        }

        if (UnusedSymbols < 0)
        {
            errors.Add($"UnusedSymbols must be non-negative: {UnusedSymbols}");
        }

        if (UnusedFiles < 0)
        {
            errors.Add($"UnusedFiles must be non-negative: {UnusedFiles}");
        }

        if (AnalyzedFiles < 0)
        {
            errors.Add($"AnalyzedFiles must be non-negative: {AnalyzedFiles}");
        }

        if (ExcludedFiles < 0)
        {
            errors.Add($"ExcludedFiles must be non-negative: {ExcludedFiles}");
        }

        if (AnalysisTime < TimeSpan.Zero)
        {
            errors.Add($"AnalysisTime must be non-negative: {AnalysisTime}");
        }

        // Logical consistency checks
        if (UnusedFiles > TotalSourceFiles)
        {
            errors.Add($"UnusedFiles ({UnusedFiles}) cannot be greater than TotalSourceFiles ({TotalSourceFiles})");
        }

        if (UnusedSymbols > TotalSymbols)
        {
            errors.Add($"UnusedSymbols ({UnusedSymbols}) cannot be greater than TotalSymbols ({TotalSymbols})");
        }

        var totalAccountedFiles = AnalyzedFiles + ExcludedFiles;
        if (totalAccountedFiles > TotalSourceFiles)
        {
            errors.Add($"AnalyzedFiles ({AnalyzedFiles}) + ExcludedFiles ({ExcludedFiles}) cannot be greater than TotalSourceFiles ({TotalSourceFiles})");
        }

        return errors;
    }

    /// <summary>
    /// Gets whether the project statistics are valid.
    /// </summary>
    public bool IsValid => !Validate().Any();

    /// <summary>
    /// Gets the percentage of files that are unused.
    /// </summary>
    public double UnusedFilesPercentage => TotalSourceFiles > 0 ? (double)UnusedFiles / TotalSourceFiles * 100 : 0;

    /// <summary>
    /// Gets the percentage of symbols that are unused.
    /// </summary>
    public double UnusedSymbolsPercentage => TotalSymbols > 0 ? (double)UnusedSymbols / TotalSymbols * 100 : 0;
}