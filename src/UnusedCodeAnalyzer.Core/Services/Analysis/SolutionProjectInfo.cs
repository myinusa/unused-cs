using Microsoft.Build.Construction;

namespace UnusedCodeAnalyzer.Core.Services.Analysis;

/// <summary>
/// Represents information about a project in a solution.
/// </summary>
public class SolutionProjectInfo
{
    /// <summary>
    /// Gets or sets a project name.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the absolute path to the project file.
    /// </summary>
    public string Path { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the project GUID.
    /// </summary>
    public Guid Guid { get; set; }

    /// <summary>
    /// Gets or sets the project type.
    /// </summary>
    public SolutionProjectType ProjectType { get; set; }
}