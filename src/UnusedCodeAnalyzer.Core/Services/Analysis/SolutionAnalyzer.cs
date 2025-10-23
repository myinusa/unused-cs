using Microsoft.CodeAnalysis;
using Microsoft.Extensions.Logging;
using UnusedCodeAnalyzer.Core.Interfaces;
using UnusedCodeAnalyzer.Core.Models.Analysis;
using UnusedCodeAnalyzer.Core.Models.Configuration;
using UnusedCodeAnalyzer.Core.Models.Enums;

namespace UnusedCodeAnalyzer.Core.Services.Analysis;

/// <summary>
/// Service for analyzing .NET solutions to identify unused code and files.
/// </summary>
public class SolutionAnalyzer : ISolutionAnalyzer
{
    private readonly IWorkspaceLoader _workspaceLoader;
    private readonly IProjectAnalyzer _projectAnalyzer;
    private readonly ILogger<SolutionAnalyzer> _logger;
    private readonly IPerformanceMonitor _performanceMonitor;

    /// <summary>
    /// Initializes a new instance of the <see cref="SolutionAnalyzer"/> class.
    /// </summary>
    /// <param name="workspaceLoader">The workspace loader service.</param>
    /// <param name="projectAnalyzer">The project analyzer service.</param>
    /// <param name="logger">The logger.</param>
    /// <param name="performanceMonitor">The performance monitor.</param>
    public SolutionAnalyzer(
        IWorkspaceLoader workspaceLoader,
        IProjectAnalyzer projectAnalyzer,
        ILogger<SolutionAnalyzer> logger,
        IPerformanceMonitor performanceMonitor)
    {
        _workspaceLoader = workspaceLoader ?? throw new ArgumentNullException(nameof(workspaceLoader));
        _projectAnalyzer = projectAnalyzer ?? throw new ArgumentNullException(nameof(projectAnalyzer));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _performanceMonitor = performanceMonitor ?? throw new ArgumentNullException(nameof(performanceMonitor));
    }

    /// <summary>
    /// Analyzes a solution to identify unused code and files.
    /// </summary>
    /// <param name="solutionPath">The path to the .sln file.</param>
    /// <param name="configuration">The analysis configuration.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the analysis operation and contains the solution analysis results.</returns>
    public async Task<SolutionAnalysis> AnalyzeSolutionAsync(
        string solutionPath,
        AnalysisConfiguration configuration,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(solutionPath))
        {
            throw new ArgumentException("Solution path cannot be null or empty.", nameof(solutionPath));
        }

        if (configuration == null)
        {
            throw new ArgumentNullException(nameof(configuration));
        }

        var analysisStartTime = DateTime.UtcNow;
        _logger.LogInformation("Starting solution analysis: {SolutionPath}", solutionPath);

        using var analysisOperation = _performanceMonitor.StartOperation("SolutionAnalysis", new Dictionary<string, object>
        {
            ["SolutionPath"] = solutionPath,
            ["ConfigurationHash"] = configuration.GetHashCode().ToString()
        });

        try
        {
            // Validate solution can be analyzed
            _logger.LogDebug("Validating solution before analysis");
            var validationErrors = await ValidateSolutionAsync(solutionPath, cancellationToken);
            if (validationErrors.Any())
            {
                throw new InvalidOperationException($"Solution validation failed: {string.Join(", ", validationErrors)}");
            }

            // Load the solution
            _logger.LogDebug("Loading solution workspace");
            var (workspace, solution) = await _workspaceLoader.LoadSolutionAsync(solutionPath, cancellationToken: cancellationToken);

            var solutionAnalysis = new SolutionAnalysis
            {
                SolutionPath = solutionPath,
                SolutionName = Path.GetFileNameWithoutExtension(solutionPath),
                AnalysisTime = analysisStartTime,
                Configuration = configuration
            };

            var projectAnalysisTasks = new List<Task<ProjectAnalysis>>();
            var projectAnalysisTimes = new Dictionary<string, TimeSpan>();

            // Analyze each project in parallel with limited concurrency
            var semaphore = new SemaphoreSlim(Environment.ProcessorCount);
            var projects = solution.Projects.Where(p => !ShouldExcludeProject(p.FilePath, configuration)).ToList();

            _logger.LogInformation("Analyzing {ProjectCount} projects", projects.Count);

            foreach (var project in projects)
            {
                projectAnalysisTasks.Add(AnalyzeProjectWithConcurrencyControlAsync(
                    project, solution, configuration, semaphore, projectAnalysisTimes, cancellationToken));
            }

            // Wait for all project analyses to complete
            var projectAnalyses = await Task.WhenAll(projectAnalysisTasks);

            // Aggregate results
            solutionAnalysis.Projects.AddRange(projectAnalyses.Where(p => p != null));
            solutionAnalysis.Statistics = CalculateSolutionStatistics(solutionAnalysis.Projects, projectAnalysisTimes);
            solutionAnalysis.AnalysisDuration = DateTime.UtcNow - analysisStartTime;

            // Collect warnings from all projects
            foreach (var projectAnalysis in solutionAnalysis.Projects)
            {
                // Add project-level warnings to solution warnings
                // (Note: Individual project warnings would be added during project analysis)
            }

            // Record performance metrics
            _performanceMonitor.RecordMetric("TotalProjects", solutionAnalysis.Statistics.TotalProjects, "count");
            _performanceMonitor.RecordMetric("TotalFiles", solutionAnalysis.Statistics.TotalFiles, "count");
            _performanceMonitor.RecordMetric("TotalSymbols", solutionAnalysis.Statistics.TotalSymbols, "count");
            _performanceMonitor.RecordMetric("UnusedFiles", solutionAnalysis.Statistics.UnusedFiles, "count");
            _performanceMonitor.RecordMetric("UnusedSymbols", solutionAnalysis.Statistics.UnusedSymbols, "count");
            _performanceMonitor.RecordMetric("AnalysisDuration", solutionAnalysis.AnalysisDuration.TotalSeconds, "seconds");

            _logger.LogInformation(
                "Solution analysis completed in {Duration}. Found {UnusedFiles} unused files and {UnusedSymbols} unused symbols.",
                solutionAnalysis.AnalysisDuration,
                solutionAnalysis.Statistics.UnusedFiles,
                solutionAnalysis.Statistics.UnusedSymbols);

            return solutionAnalysis;
        }
        catch (OperationCanceledException)
        {
            _logger.LogWarning("Solution analysis was cancelled: {SolutionPath}", solutionPath);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to analyze solution: {SolutionPath}", solutionPath);
            throw;
        }
    }

    /// <summary>
    /// Validates that a solution can be analyzed.
    /// </summary>
    /// <param name="solutionPath">The path to the .sln file.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the validation operation and contains a list of validation errors.</returns>
    public async Task<List<string>> ValidateSolutionAsync(
        string solutionPath,
        CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Validating solution: {SolutionPath}", solutionPath);

        using var validationOperation = _performanceMonitor.StartOperation("SolutionValidation", new Dictionary<string, object>
        {
            ["SolutionPath"] = solutionPath
        });

        try
        {
            var errors = await _workspaceLoader.ValidateSolutionAsync(solutionPath, cancellationToken);

            if (errors.Any())
            {
                _logger.LogWarning("Solution validation failed with {ErrorCount} errors: {Errors}",
                    errors.Count, string.Join("; ", errors));
            }
            else
            {
                _logger.LogDebug("Solution validation passed: {SolutionPath}", solutionPath);
            }

            return errors;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during solution validation: {SolutionPath}", solutionPath);
            return new List<string> { $"Validation error: {ex.Message}" };
        }
    }

    /// <summary>
    /// Gets the projects in a solution without performing full analysis.
    /// </summary>
    /// <param name="solutionPath">The path to the .sln file.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the operation and contains a list of project paths.</returns>
    public async Task<List<string>> GetSolutionProjectsAsync(
        string solutionPath,
        CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Getting projects from solution: {SolutionPath}", solutionPath);

        using var getProjectsOperation = _performanceMonitor.StartOperation("GetSolutionProjects", new Dictionary<string, object>
        {
            ["SolutionPath"] = solutionPath
        });

        try
        {
            var projectInfos = await _workspaceLoader.GetSolutionProjectInfoAsync(solutionPath, cancellationToken);
            var projectPaths = projectInfos.Select(pi => pi.Path).ToList();

            _logger.LogDebug("Found {ProjectCount} projects in solution: {SolutionPath}",
                projectPaths.Count, solutionPath);

            return projectPaths;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get projects from solution: {SolutionPath}", solutionPath);
            throw;
        }
    }

    /// <summary>
    /// Estimates the analysis time for a solution.
    /// </summary>
    /// <param name="solutionPath">The path to the .sln file.</param>
    /// <param name="configuration">The analysis configuration.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the estimation operation and contains the estimated duration.</returns>
    public async Task<TimeSpan> EstimateAnalysisTimeAsync(
        string solutionPath,
        AnalysisConfiguration configuration,
        CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Estimating analysis time for solution: {SolutionPath}", solutionPath);

        using var estimationOperation = _performanceMonitor.StartOperation("EstimateAnalysisTime", new Dictionary<string, object>
        {
            ["SolutionPath"] = solutionPath
        });

        try
        {
            // Get basic project information without full loading
            var projectInfos = await _workspaceLoader.GetSolutionProjectInfoAsync(solutionPath, cancellationToken);
            var projectCount = projectInfos.Count();

            // Base estimation: ~30 seconds per project for small projects, more for larger ones
            // This is a rough estimate - actual time depends on project complexity
            var baseTimePerProject = TimeSpan.FromSeconds(30);
            var estimatedTime = TimeSpan.FromTicks(baseTimePerProject.Ticks * projectCount);

            // Adjust for configuration complexity
            if (configuration.Options.AnalyzeGeneratedCode)
            {
                estimatedTime = TimeSpan.FromTicks((long)(estimatedTime.Ticks * 1.5));
            }

            if (configuration.Performance.EnableParallelProcessing)
            {
                // Parallel processing can reduce time by number of cores, but with diminishing returns
                var parallelismFactor = Math.Min(Environment.ProcessorCount, projectCount);
                var efficiency = 0.7 + (0.3 / parallelismFactor); // Diminishing returns
                estimatedTime = TimeSpan.FromTicks((long)(estimatedTime.Ticks / (parallelismFactor * efficiency)));
            }

            _logger.LogDebug("Estimated analysis time for {ProjectCount} projects: {EstimatedTime}",
                projectCount, estimatedTime);

            return estimatedTime;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to estimate analysis time for solution: {SolutionPath}", solutionPath);
            // Return a conservative estimate if estimation fails
            return TimeSpan.FromMinutes(10);
        }
    }

    /// <summary>
    /// Analyzes a project with concurrency control.
    /// </summary>
    private async Task<ProjectAnalysis?> AnalyzeProjectWithConcurrencyControlAsync(
        Project project,
        Solution solution,
        AnalysisConfiguration configuration,
        SemaphoreSlim semaphore,
        Dictionary<string, TimeSpan> projectAnalysisTimes,
        CancellationToken cancellationToken)
    {
        await semaphore.WaitAsync(cancellationToken);
        try
        {
            var projectStartTime = DateTime.UtcNow;
            _logger.LogDebug("Starting analysis of project: {ProjectName}", project.Name);

            var projectAnalysis = await _projectAnalyzer.AnalyzeProjectAsync(
                project, configuration, solution, cancellationToken);

            var analysisTime = DateTime.UtcNow - projectStartTime;
            projectAnalysisTimes[project.Name] = analysisTime;

            _logger.LogDebug("Completed analysis of project {ProjectName} in {Duration}",
                project.Name, analysisTime);

            return projectAnalysis;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to analyze project: {ProjectName}", project.Name);

            // Return a minimal analysis with error information
            return new ProjectAnalysis
            {
                ProjectPath = project.FilePath,
                ProjectName = project.Name,
                TargetFramework = project.TargetFramework ?? "Unknown",
                Warnings = new List<AnalysisWarning>
                {
                    new()
                    {
                        Code = "ERROR001",
                        Message = $"Project analysis failed: {ex.Message}",
                        Severity = WarningSeverity.Error,
                        ProjectName = project.Name
                    }
                }
            };
        }
        finally
        {
            semaphore.Release();
        }
    }

    /// <summary>
    /// Determines if a project should be excluded from analysis.
    /// </summary>
    private bool ShouldExcludeProject(string projectPath, AnalysisConfiguration configuration)
    {
        // This would integrate with IIgnoreRuleEngine in a full implementation
        // For now, implement basic exclusion logic

        if (configuration.Options.ExcludeTestProjects &&
            (projectPath.Contains(".Test", StringComparison.OrdinalIgnoreCase) ||
             projectPath.Contains(".Tests", StringComparison.OrdinalIgnoreCase)))
        {
            return true;
        }

        return false;
    }

    /// <summary>
    /// Calculates solution-level statistics from project analyses.
    /// </summary>
    private AnalysisStatistics CalculateSolutionStatistics(
        List<ProjectAnalysis> projectAnalyses,
        Dictionary<string, TimeSpan> projectAnalysisTimes)
    {
        var statistics = new AnalysisStatistics
        {
            TotalProjects = projectAnalyses.Count,
            TotalFiles = projectAnalyses.Sum(p => p.SourceFiles.Count),
            TotalSymbols = projectAnalyses.Sum(p => p.UnusedSymbols.Count + p.SourceFiles.Sum(sf => sf.UsedSymbols)),
            UnusedFiles = projectAnalyses.Sum(p => p.UnusedFiles.Count),
            UnusedSymbols = projectAnalyses.Sum(p => p.UnusedSymbols.Count),
            ExcludedFiles = projectAnalyses.Sum(p => p.Statistics?.ExcludedFiles ?? 0),
            ExcludedSymbols = projectAnalyses.Sum(p => p.Statistics?.ExcludedSymbols ?? 0),
            ProjectAnalysisTimes = projectAnalysisTimes,
            TotalAnalysisTime = projectAnalysisTimes.Values.Aggregate(TimeSpan.Zero, (total, time) => total + time)
        };

        // Calculate performance metrics from the performance monitor
        var currentMetrics = _performanceMonitor.GetCurrentMetrics();
        var memoryMetric = currentMetrics.FirstOrDefault(m => m.Type == PerformanceMetricType.Memory);

        statistics.Performance = new Models.Analysis.PerformanceMetrics
        {
            PeakMemoryUsage = (long)((memoryMetric?.Value ?? 0) * 1024 * 1024), // Convert MB to bytes
            SymbolsPerSecond = statistics.TotalSymbols > 0 && statistics.TotalAnalysisTime.TotalSeconds > 0
                ? statistics.TotalSymbols / statistics.TotalAnalysisTime.TotalSeconds
                : 0,
            FilesPerSecond = statistics.TotalFiles > 0 && statistics.TotalAnalysisTime.TotalSeconds > 0
                ? statistics.TotalFiles / statistics.TotalAnalysisTime.TotalSeconds
                : 0,
            SymbolDiscoveryTime = statistics.TotalAnalysisTime * 0.6,  // Estimated distribution
            ReferenceAnalysisTime = statistics.TotalAnalysisTime * 0.3,
            ReportingTime = statistics.TotalAnalysisTime * 0.1
        };

        return statistics;
    }
}