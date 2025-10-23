using UnusedCodeAnalyzer.Core.Models.Enums;

namespace UnusedCodeAnalyzer.Core.Models.Analysis;

/// <summary>
/// Represents an unused file found during analysis.
/// </summary>
public class UnusedFile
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
    /// Gets or sets when the file was last modified.
    /// </summary>
    public DateTime LastModified { get; set; }

    /// <summary>
    /// Gets or sets the size of the file in bytes.
    /// </summary>
    public long FileSize { get; set; }

    /// <summary>
    /// Gets or sets the estimated number of lines of code.
    /// </summary>
    public int EstimatedLinesOfCode { get; set; }

    /// <summary>
    /// Gets or sets the category of the file.
    /// </summary>
    public FileCategory Category { get; set; }

    /// <summary>
    /// Gets or sets the reason why the file is excluded.
    /// </summary>
    public ExclusionReason ExclusionReason { get; set; }

    /// <summary>
    /// Gets or sets potential references to this file.
    /// </summary>
    public List<string> PotentialReferences { get; set; } = new();

    /// <summary>
    /// Validates the unused file according to data model rules.
    /// </summary>
    /// <returns>A list of validation errors, empty if valid.</returns>
    public List<string> Validate()
    {
        var errors = new List<string>();

        // FilePath must exist and be a .cs file
        if (string.IsNullOrWhiteSpace(FilePath))
        {
            errors.Add("FilePath cannot be null or empty");
        }
        else if (!File.Exists(FilePath))
        {
            errors.Add($"FilePath does not exist: {FilePath}");
        }
        else if (!FilePath.EndsWith(".cs", StringComparison.OrdinalIgnoreCase))
        {
            errors.Add($"FilePath must be a .cs file: {FilePath}");
        }

        // RelativePath must be relative to project root
        if (string.IsNullOrWhiteSpace(RelativePath))
        {
            errors.Add("RelativePath cannot be null or empty");
        }

        // LastModified must be valid timestamp
        if (LastModified == default)
        {
            errors.Add("LastModified must be a valid timestamp");
        }

        // FileSize must be positive
        if (FileSize <= 0)
        {
            errors.Add($"FileSize must be positive: {FileSize}");
        }

        // EstimatedLinesOfCode must be non-negative
        if (EstimatedLinesOfCode < 0)
        {
            errors.Add($"EstimatedLinesOfCode must be non-negative: {EstimatedLinesOfCode}");
        }

        // Category must be valid FileCategory enum value
        if (!Enum.IsDefined(typeof(FileCategory), Category))
        {
            errors.Add($"Category must be a valid FileCategory value: {Category}");
        }

        // ExclusionReason must be valid ExclusionReason enum value
        if (!Enum.IsDefined(typeof(ExclusionReason), ExclusionReason))
        {
            errors.Add($"ExclusionReason must be a valid ExclusionReason value: {ExclusionReason}");
        }

        // Validate that the file has actual content
        if (EstimatedLinesOfCode == 0 && Category == FileCategory.Code)
        {
            errors.Add("Code files should have at least some lines of code");
        }

        return errors;
    }

    /// <summary>
    /// Gets whether the unused file is valid.
    /// </summary>
    public bool IsValid => !Validate().Any();

    /// <summary>
    /// Gets the file extension without the dot.
    /// </summary>
    public string FileExtension => Path.GetExtension(FilePath).TrimStart('.');
}