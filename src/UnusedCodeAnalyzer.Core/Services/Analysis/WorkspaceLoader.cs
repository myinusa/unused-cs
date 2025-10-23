using Microsoft.Build.Construction;
using Microsoft.Build.Evaluation;
using Microsoft.Build.Locator;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.MSBuild;
using Microsoft.Extensions.Logging;
using UnusedCodeAnalyzer.Core.Interfaces;
using UnusedCodeAnalyzer.Common.Logging;

namespace UnusedCodeAnalyzer.Core.Services.Analysis;

/// <summary>
/// Service for loading and managing MSBuild workspaces and solutions.
/// </summary>
public class WorkspaceLoader : IWorkspaceLoader, IDisposable
{
    private readonly ILogger<WorkspaceLoader> _logger;
    private MSBuildWorkspace? _workspace;
    private bool _disposed;

    /// <summary>
    /// Initializes a new instance of the <see cref="WorkspaceLoader"/> class.
    /// </summary>
    /// <param name="logger">The logger.</param>
    public WorkspaceLoader(ILogger<WorkspaceLoader> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        InitializeMSBuildLocator();
    }

    /// <summary>
    /// Loads a solution into an MSBuild workspace.
    /// </summary>
    /// <param name="solutionPath">The path to the .sln file.</param>
    /// <param name="properties">Optional MSBuild properties.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the loading operation and contains the workspace and solution.</returns>
    public async Task<(MSBuildWorkspace Workspace, Solution Solution)> LoadSolutionAsync(
        string solutionPath,
        IDictionary<string, string>? properties = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(solutionPath))
        {
            throw new ArgumentException("Solution path cannot be null or empty.", nameof(solutionPath));
        }

        if (!File.Exists(solutionPath))
        {
            throw new FileNotFoundException($"Solution file not found: {solutionPath}");
        }

        if (!solutionPath.EndsWith(".sln", StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("Path must point to a .sln file.", nameof(solutionPath));
        }

        _logger.LogInformation("Loading solution: {SolutionPath}", solutionPath);

        try
        {
            // Dispose existing workspace if any
            _workspace?.Dispose();

            // Create new workspace with properties
            _workspace = CreateWorkspace(properties);

            // Load solution
            var solution = await _workspace.OpenSolutionAsync(solutionPath, cancellationToken);

            _logger.LogInformation(
                "Successfully loaded solution with {ProjectCount} projects",
                solution.ProjectIds.Count);

            return (_workspace, solution);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load solution: {SolutionPath}", solutionPath);
            throw;
        }
    }

    /// <summary>
    /// Gets information about projects in a solution without loading the full solution.
    /// </summary>
    /// <param name="solutionPath">The path to the .sln file.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the operation and contains project information.</returns>
    public async Task<IEnumerable<SolutionProjectInfo>> GetSolutionProjectInfoAsync(
        string solutionPath,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(solutionPath))
        {
            throw new ArgumentException("Solution path cannot be null or empty.", nameof(solutionPath));
        }

        if (!File.Exists(solutionPath))
        {
            throw new FileNotFoundException($"Solution file not found: {solutionPath}");
        }

        _logger.LogDebug("Reading solution file: {SolutionPath}", solutionPath);

        try
        {
            var solutionFile = SolutionFile.Parse(solutionPath);
            var projectInfos = new List<SolutionProjectInfo>();

            foreach (var project in solutionFile.ProjectsInOrder)
            {
                if (project.ProjectType == SolutionProjectType.SolutionFolder)
                {
                    continue;
                }

                var absolutePath = GetAbsolutePath(project.AbsolutePath, solutionPath);

                if (File.Exists(absolutePath))
                {
                    projectInfos.Add(new SolutionProjectInfo
                    {
                        Name = project.ProjectName,
                        Path = absolutePath,
                        Guid = project.ProjectGuid,
                        ProjectType = project.ProjectType
                    });
                }
                else
                {
                    _logger.LogWarning("Project file not found: {ProjectPath}", absolutePath);
                }
            }

            _logger.LogDebug(
                "Found {ProjectCount} projects in solution",
                projectInfos.Count);

            return await Task.FromResult(projectInfos);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to read solution file: {SolutionPath}", solutionPath);
            throw;
        }
    }

    /// <summary>
    /// Validates that a solution can be loaded.
    /// </summary>
    /// <param name="solutionPath">The path to the .sln file.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the validation operation and contains validation errors.</returns>
    public async Task<List<string>> ValidateSolutionAsync(
        string solutionPath,
        CancellationToken cancellationToken = default)
    {
        var errors = new List<string>();

        try
        {
            // Basic file existence and format validation
            if (string.IsNullOrWhiteSpace(solutionPath))
            {
                errors.Add("Solution path cannot be null or empty");
                return await Task.FromResult(errors);
            }

            if (!File.Exists(solutionPath))
            {
                errors.Add($"Solution file not found: {solutionPath}");
                return await Task.FromResult(errors);
            }

            if (!solutionPath.EndsWith(".sln", StringComparison.OrdinalIgnoreCase))
            {
                errors.Add("Path must point to a .sln file");
                return await Task.FromResult(errors);
            }

            // Try to parse the solution file
            try
            {
                var solutionFile = SolutionFile.Parse(solutionPath);

                if (solutionFile.ProjectsInOrder.Count == 0)
                {
                    errors.Add("Solution contains no projects");
                }

                // Validate project references
                var validProjects = 0;
                foreach (var project in solutionFile.ProjectsInOrder)
                {
                    if (project.ProjectType == SolutionProjectType.SolutionFolder)
                    {
                        continue;
                    }

                    var absolutePath = GetAbsolutePath(project.AbsolutePath, solutionPath);
                    if (File.Exists(absolutePath))
                    {
                        validProjects++;
                    }
                    else
                    {
                        errors.Add($"Project file not found: {absolutePath}");
                    }
                }

                if (validProjects == 0)
                {
                    errors.Add("Solution contains no valid project files");
                }
            }
            catch (Exception ex)
            {
                errors.Add($"Failed to parse solution file: {ex.Message}");
            }

            return await Task.FromResult(errors);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error validating solution: {SolutionPath}", solutionPath);
            errors.Add($"Validation error: {ex.Message}");
            return await Task.FromResult(errors);
        }
    }

    /// <summary>
    /// Gets the current workspace.
    /// </summary>
    /// <returns>The current MSBuild workspace.</returns>
    public MSBuildWorkspace? GetCurrentWorkspace()
    {
        return _workspace;
    }

    /// <summary>
    /// Clears the current workspace and releases resources.
    /// </summary>
    public void ClearWorkspace()
    {
        try
        {
            _workspace?.Dispose();
            _workspace = null;
            _logger.LogDebug("Workspace cleared");
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error clearing workspace");
        }
    }

    /// <summary>
    /// Initializes the MSBuild locator to find MSBuild installations.
    /// </summary>
    private static void InitializeMSBuildLocator()
    {
        if (!MSBuildLocator.IsRegistered)
        {
            MSBuildLocator.RegisterDefaults();
        }
    }

    /// <summary>
    /// Creates a new MSBuild workspace with optional properties.
    /// </summary>
    /// <param name="properties">Optional MSBuild properties.</param>
    /// <returns>A new MSBuild workspace.</returns>
    private static MSBuildWorkspace CreateWorkspace(IDictionary<string, string>? properties)
    {
        var workspaceProperties = properties ?? new Dictionary<string, string>
        {
            // Set default properties for analysis
            { "Configuration", "Release" },
            { "Platform", "AnyCPU" },
            { "BuildProjectReferences", "false" }, // Don't build during analysis
            { "SkipInvalidConfigurations", "true" } // Skip configurations that can't be loaded
        };

        return MSBuildWorkspace.Create(workspaceProperties);
    }

    /// <summary>
    /// Gets an absolute path from a potentially relative path.
    /// </summary>
    /// <param name="path">The path to resolve.</param>
    /// <param name="basePath">The base path for relative paths.</param>
    /// <returns>The absolute path.</returns>
    private static string GetAbsolutePath(string path, string basePath)
    {
        if (Path.IsPathRooted(path))
        {
            return path;
        }

        var baseDirectory = Path.GetDirectoryName(basePath) ?? Path.GetDirectoryName(Path.GetFullPath(basePath));
        return Path.GetFullPath(Path.Combine(baseDirectory ?? "", path));
    }

    /// <summary>
    /// Releases unmanaged resources.
    /// </summary>
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// Releases unmanaged and managed resources.
    /// </summary>
    /// <param name="disposing">Whether to dispose managed resources.</param>
    protected virtual void Dispose(bool disposing)
    {
        if (!_disposed && disposing)
        {
            ClearWorkspace();
            _disposed = true;
        }
    }
}

/// <summary>
/// Represents information about a project in a solution.
/// </summary>
public class SolutionProjectInfo
{
    /// <summary>
    /// Gets or sets the project name.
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