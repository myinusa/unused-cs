using UnusedCodeAnalyzer.Core.Models.Enums;

namespace UnusedCodeAnalyzer.Core.Models.Analysis;

/// <summary>
/// Represents the analysis results for a source file.
/// </summary>
public class SourceFileAnalysis
{
    /// <summary>
    /// Gets or sets the absolute file path.
    /// </summary>
    public string FilePath { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the relative path from project root.
    /// </summary>
    public string RelativePath { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the total number of symbols in the file.
    /// </summary>
    public int TotalSymbols { get; set; }

    /// <summary>
    /// Gets or sets the number of used symbols in the file.
    /// </summary>
    public int UsedSymbols { get; set; }

    /// <summary>
    /// Gets or sets the number of unused symbols in the file.
    /// </summary>
    public int UnusedSymbols { get; set; }

    /// <summary>
    /// Gets or sets the list of unused symbols in the file.
    /// </summary>
    public List<UnusedSymbol> UnusedSymbolsList { get; set; } = new();

    /// <summary>
    /// Gets or sets whether the file is completely unused.
    /// </summary>
    public bool IsCompletelyUnused { get; set; }

    /// <summary>
    /// Gets or sets the analysis status of the file.
    /// </summary>
    public FileAnalysisStatus Status { get; set; }

    /// <summary>
    /// Gets or sets the list of reasons for exclusion (if any).
    /// </summary>
    public List<string> Exclusions { get; set; } = new();

    /// <summary>
    /// Validates the source file analysis according to data model rules.
    /// </summary>
    /// <returns>A list of validation errors, empty if valid.</returns>
    public List<string> Validate()
    {
        var errors = new List<string>();

        // FilePath must exist within project
        if (string.IsNullOrWhiteSpace(FilePath))
        {
            errors.Add("FilePath cannot be null or empty");
        }
        else if (!File.Exists(FilePath))
        {
            errors.Add($"FilePath does not exist: {FilePath}");
        }

        // RelativePath must be relative to project root
        if (string.IsNullOrWhiteSpace(RelativePath))
        {
            errors.Add("RelativePath cannot be null or empty");
        }

        // Symbol counts must be non-negative
        if (TotalSymbols < 0)
        {
            errors.Add($"TotalSymbols must be non-negative: {TotalSymbols}");
        }

        if (UsedSymbols < 0)
        {
            errors.Add($"UsedSymbols must be non-negative: {UsedSymbols}");
        }

        if (UnusedSymbols < 0)
        {
            errors.Add($"UnusedSymbols must be non-negative: {UnusedSymbols}");
        }

        // TotalSymbols >= UnusedSymbols + UsedSymbols
        var calculatedUsed = TotalSymbols - UnusedSymbols;
        if (calculatedUsed != UsedSymbols)
        {
            errors.Add($"Symbol counts inconsistent: TotalSymbols({TotalSymbols}) != UsedSymbols({UsedSymbols}) + UnusedSymbols({UnusedSymbols})");
        }

        // Validate that the UnusedSymbolsList count matches UnusedSymbols count
        if (UnusedSymbolsList.Count != UnusedSymbols)
        {
            errors.Add($"UnusedSymbolsList count ({UnusedSymbolsList.Count}) does not match UnusedSymbols count ({UnusedSymbols})");
        }

        // Validate each unused symbol in the list
        foreach (var symbol in UnusedSymbolsList)
        {
            var symbolErrors = symbol.Validate();
            errors.AddRange(symbolErrors.Select(e => $"UnusedSymbol {symbol.SymbolName}: {e}"));
        }

        // Status must be valid FileAnalysisStatus enum value
        if (!Enum.IsDefined(typeof(FileAnalysisStatus), Status))
        {
            errors.Add($"Status must be a valid FileAnalysisStatus value: {Status}");
        }

        // IsCompletelyUnused should be consistent with Status
        if (Status == FileAnalysisStatus.CompletelyUnused && !IsCompletelyUnused)
        {
            errors.Add("IsCompletelyUnused should be true when Status is CompletelyUnused");
        }
        else if (Status != FileAnalysisStatus.CompletelyUnused && IsCompletelyUnused)
        {
            errors.Add("IsCompletelyUnused should be false when Status is not CompletelyUnused");
        }

        return errors;
    }

    /// <summary>
    /// Gets whether the source file analysis is valid.
    /// </summary>
    public bool IsValid => !Validate().Any();
}