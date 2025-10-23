namespace UnusedCodeAnalyzer.Core.Models.Analysis;

/// <summary>
/// Represents the analysis results for a single project.
/// </summary>
public class ProjectAnalysis
{
    /// <summary>
    /// Gets or sets the path to the project file.
    /// </summary>
    public string ProjectPath { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the name of the project.
    /// </summary>
    public string ProjectName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the target framework of the project.
    /// </summary>
    public string TargetFramework { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the list of source file analyses.
    /// </summary>
    public List<SourceFileAnalysis> SourceFiles { get; set; } = new();

    /// <summary>
    /// Gets or sets the list of unused symbols found in the project.
    /// </summary>
    public List<UnusedSymbol> UnusedSymbols { get; set; } = new();

    /// <summary>
    /// Gets or sets the list of unused files found in the project.
    /// </summary>
    public List<UnusedFile> UnusedFiles { get; set; } = new();

    /// <summary>
    /// Gets or sets the project-specific statistics.
    /// </summary>
    public ProjectStatistics Statistics { get; set; } = new();

    /// <summary>
    /// Gets or sets the list of analysis warnings.
    /// </summary>
    public List<string> Warnings { get; set; } = new();

    /// <summary>
    /// Gets or sets the list of project references.
    /// </summary>
    public List<string> ProjectReferences { get; set; } = new();

    /// <summary>
    /// Gets or sets the list of package references.
    /// </summary>
    public List<string> PackageReferences { get; set; } = new();

    /// <summary>
    /// Validates the project analysis according to data model rules.
    /// </summary>
    /// <returns>A list of validation errors, empty if valid.</returns>
    public List<string> Validate()
    {
        var errors = new List<string>();

        // ProjectPath must exist and be a valid .csproj file
        if (string.IsNullOrWhiteSpace(ProjectPath))
        {
            errors.Add("ProjectPath cannot be null or empty");
        }
        else if (!File.Exists(ProjectPath))
        {
            errors.Add($"ProjectPath does not exist: {ProjectPath}");
        }
        else if (!ProjectPath.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase))
        {
            errors.Add($"ProjectPath must be a .csproj file: {ProjectPath}");
        }

        // ProjectName must be non-empty
        if (string.IsNullOrWhiteSpace(ProjectName))
        {
            errors.Add("ProjectName cannot be null or empty");
        }

        // TargetFramework must be valid .NET framework identifier
        if (string.IsNullOrWhiteSpace(TargetFramework))
        {
            errors.Add("TargetFramework cannot be null or empty");
        }

        // SourceFiles must not be empty for projects with .cs files
        if (!SourceFiles.Any())
        {
            // Check if there are any .cs files in the project directory
            var projectDir = Path.GetDirectoryName(ProjectPath);
            if (projectDir != null && Directory.GetFiles(projectDir, "*.cs", SearchOption.AllDirectories).Any())
            {
                errors.Add("SourceFiles should not be empty for projects with .cs files");
            }
        }

        // Validate each source file
        foreach (var sourceFile in SourceFiles)
        {
            var fileErrors = sourceFile.Validate();
            errors.AddRange(fileErrors.Select(e => $"SourceFile {sourceFile.FilePath}: {e}"));
        }

        // Validate each unused symbol
        foreach (var symbol in UnusedSymbols)
        {
            var symbolErrors = symbol.Validate();
            errors.AddRange(symbolErrors.Select(e => $"Symbol {symbol.SymbolName}: {e}"));
        }

        // Validate each unused file
        foreach (var file in UnusedFiles)
        {
            var fileErrors = file.Validate();
            errors.AddRange(fileErrors.Select(e => $"UnusedFile {file.FilePath}: {e}"));
        }

        return errors;
    }

    /// <summary>
    /// Gets whether the project analysis is valid.
    /// </summary>
    public bool IsValid => !Validate().Any();
}