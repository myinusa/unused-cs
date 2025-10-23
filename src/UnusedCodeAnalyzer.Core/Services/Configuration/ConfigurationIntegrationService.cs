using Microsoft.CodeAnalysis;
using Microsoft.Extensions.Logging;
using UnusedCodeAnalyzer.Core.Interfaces;
using UnusedCodeAnalyzer.Core.Models.Configuration;
using UnusedCodeAnalyzer.Core.Models.Enums;

namespace UnusedCodeAnalyzer.Core.Services.Configuration;

/// <summary>
/// Service that integrates configuration system with core analysis services.
/// </summary>
public class ConfigurationIntegrationService
{
    private readonly IConfigurationLoader _configurationLoader;
    private readonly IIgnoreRuleEngine _ignoreRuleEngine;
    private readonly ISolutionAnalyzer _solutionAnalyzer;
    private readonly ISymbolAnalyzer _symbolAnalyzer;
    private readonly IFileAnalyzer _fileAnalyzer;
    private readonly ILogger<ConfigurationIntegrationService> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="ConfigurationIntegrationService"/> class.
    /// </summary>
    /// <param name="configurationLoader">The configuration loader service.</param>
    /// <param name="ignoreRuleEngine">The ignore rule engine service.</param>
    /// <param name="solutionAnalyzer">The solution analyzer service.</param>
    /// <param name="symbolAnalyzer">The symbol analyzer service.</param>
    /// <param name="fileAnalyzer">The file analyzer service.</param>
    /// <param name="logger">The logger.</param>
    public ConfigurationIntegrationService(
        IConfigurationLoader configurationLoader,
        IIgnoreRuleEngine ignoreRuleEngine,
        ISolutionAnalyzer solutionAnalyzer,
        ISymbolAnalyzer symbolAnalyzer,
        IFileAnalyzer fileAnalyzer,
        ILogger<ConfigurationIntegrationService> logger)
    {
        _configurationLoader = configurationLoader ?? throw new ArgumentNullException(nameof(configurationLoader));
        _ignoreRuleEngine = ignoreRuleEngine ?? throw new ArgumentNullException(nameof(ignoreRuleEngine));
        _solutionAnalyzer = solutionAnalyzer ?? throw new ArgumentNullException(nameof(solutionAnalyzer));
        _symbolAnalyzer = symbolAnalyzer ?? throw new ArgumentNullException(nameof(symbolAnalyzer));
        _fileAnalyzer = fileAnalyzer ?? throw new ArgumentNullException(nameof(fileAnalyzer));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Loads and validates configuration for a solution analysis.
    /// </summary>
    /// <param name="solutionPath">Path to the solution file.</param>
    /// <param name="customConfigPath">Optional custom configuration file path.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task that represents the operation and contains the validated configuration.</returns>
    public async Task<ConfigurationIntegrationResult> LoadSolutionConfigurationAsync(
        string solutionPath,
        string? customConfigPath = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(solutionPath))
        {
            throw new ArgumentException("Solution path cannot be null or empty.", nameof(solutionPath));
        }

        _logger.LogInformation("Loading configuration for solution: {SolutionPath}", solutionPath);

        try
        {
            AnalysisConfiguration configuration;

            if (!string.IsNullOrWhiteSpace(customConfigPath))
            {
                _logger.LogDebug("Loading custom configuration from: {ConfigPath}", customConfigPath);
                configuration = await _configurationLoader.LoadConfigurationAsync(customConfigPath, cancellationToken);
            }
            else
            {
                var solutionDirectory = Path.GetDirectoryName(solutionPath);
                if (string.IsNullOrEmpty(solutionDirectory))
                {
                    throw new InvalidOperationException($"Cannot determine solution directory from path: {solutionPath}");
                }

                _logger.LogDebug("Loading configuration from solution directory: {SolutionDirectory}", solutionDirectory);
                configuration = await _configurationLoader.LoadConfigurationFromDirectoryAsync(solutionDirectory, cancellationToken);
            }

            // Validate configuration
            var validationErrors = _configurationLoader.ValidateConfiguration(configuration);
            if (validationErrors.Any())
            {
                var errorMessage = $"Configuration validation failed: {string.Join(", ", validationErrors)}";
                _logger.LogError(errorMessage);
                return new ConfigurationIntegrationResult
                {
                    Success = false,
                    Configuration = configuration,
                    Errors = validationErrors,
                    Warnings = new List<string>()
                };
            }

            // Get effective ignore rules
            var effectiveRules = _ignoreRuleEngine.GetEffectiveRules(configuration.IgnoreRules);
            var ruleValidationWarnings = _ignoreRuleEngine.ValidateIgnoreRules(configuration.IgnoreRules).ToList();

            _logger.LogInformation("Successfully loaded and validated configuration with {RuleCount} effective rules",
                effectiveRules.FilePatterns.Count + effectiveRules.SymbolPatterns.Count +
                effectiveRules.ProjectPatterns.Count + effectiveRules.ReflectionPatterns.Count +
                effectiveRules.AttributePatterns.Count);

            return new ConfigurationIntegrationResult
            {
                Success = true,
                Configuration = configuration,
                EffectiveIgnoreRules = effectiveRules,
                Warnings = ruleValidationWarnings
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load configuration for solution: {SolutionPath}", solutionPath);
            return new ConfigurationIntegrationResult
            {
                Success = false,
                Errors = new List<string> { ex.Message }
            };
        }
    }

    /// <summary>
    /// Applies ignore rules to a symbol analyzer session.
    /// </summary>
    /// <param name="symbol">The symbol to analyze.</param>
    /// <param name="configuration">The analysis configuration.</param>
    /// <param name="compilation">The compilation context.</param>
    /// <returns>A task that represents the operation and contains the ignore result.</returns>
    public async Task<SymbolIgnoreResult> ApplyIgnoreRulesToSymbolAsync(
        ISymbol symbol,
        AnalysisConfiguration configuration,
        Compilation compilation)
    {
        if (symbol == null)
        {
            throw new ArgumentNullException(nameof(symbol));
        }

        if (configuration == null)
        {
            throw new ArgumentNullException(nameof(configuration));
        }

        if (compilation == null)
        {
            throw new ArgumentNullException(nameof(compilation));
        }

        _logger.LogTrace("Applying ignore rules to symbol: {SymbolName}", symbol.Name);

        var ignoreResult = new SymbolIgnoreResult
        {
            Symbol = symbol,
            ShouldIgnore = false,
            Reasons = new List<string>()
        };

        // Check ignore rules
        if (_ignoreRuleEngine.ShouldIgnoreSymbol(symbol, configuration.IgnoreRules))
        {
            ignoreResult.ShouldIgnore = true;
            ignoreResult.Reasons.AddRange(_ignoreRuleEngine.GetIgnoreReasons(symbol, configuration.IgnoreRules));
        }

        // Check reflection patterns (research.md#3 false positive mitigation)
        if (_ignoreRuleEngine.MatchesReflectionPattern(symbol, configuration.IgnoreRules))
        {
            ignoreResult.ShouldIgnore = true;
            ignoreResult.Reasons.Add("Matches reflection pattern - may be accessed dynamically");
            ignoreResult.IsReflectionMatch = true;
        }

        // Check attribute patterns
        if (_ignoreRuleEngine.MatchesAttributePattern(symbol, configuration.IgnoreRules))
        {
            ignoreResult.ShouldIgnore = true;
            ignoreResult.Reasons.Add("Matches attribute pattern");
            ignoreResult.IsAttributeMatch = true;
        }

        // Check if symbol is accessed through dependency injection
        var isDIUsage = await IsDependencyInjectionUsageAsync(symbol, compilation);
        if (isDIUsage)
        {
            ignoreResult.ShouldIgnore = true;
            ignoreResult.Reasons.Add("Used through dependency injection");
            ignoreResult.IsDIUsage = true;
        }

        return ignoreResult;
    }

    /// <summary>
    /// Applies ignore rules to a file analyzer session.
    /// </summary>
    /// <param name="document">The document representing the file.</param>
    /// <param name="configuration">The analysis configuration.</param>
    /// <returns>A task that represents the operation and contains the ignore result.</returns>
    public async Task<FileIgnoreResult> ApplyIgnoreRulesToFileAsync(
        Document document,
        AnalysisConfiguration configuration)
    {
        if (document == null)
        {
            throw new ArgumentNullException(nameof(document));
        }

        if (configuration == null)
        {
            throw new ArgumentNullException(nameof(configuration));
        }

        _logger.LogTrace("Applying ignore rules to file: {FilePath}", document.FilePath);

        var (shouldIgnore, exclusionReason) = _ignoreRuleEngine.ShouldIgnoreFile(document, configuration.IgnoreRules);

        return new FileIgnoreResult
        {
            Document = document,
            ShouldIgnore = shouldIgnore,
            ExclusionReason = exclusionReason,
            Reasons = shouldIgnore ? new List<string> { $"Excluded: {exclusionReason}" } : new List<string>()
        };
    }

    /// <summary>
    /// Applies ignore rules to project analysis.
    /// </summary>
    /// <param name="project">The project to analyze.</param>
    /// <param name="configuration">The analysis configuration.</param>
    /// <returns>A task that represents the operation and contains the ignore result.</returns>
    public async Task<ProjectIgnoreResult> ApplyIgnoreRulesToProjectAsync(
        Project project,
        AnalysisConfiguration configuration)
    {
        if (project == null)
        {
            throw new ArgumentNullException(nameof(project));
        }

        if (configuration == null)
        {
            throw new ArgumentNullException(nameof(configuration));
        }

        _logger.LogTrace("Applying ignore rules to project: {ProjectName}", project.Name);

        var shouldIgnore = _ignoreRuleEngine.ShouldIgnoreProject(project, configuration.IgnoreRules);

        return new ProjectIgnoreResult
        {
            Project = project,
            ShouldIgnore = shouldIgnore,
            Reasons = shouldIgnore ? new List<string> { "Project matches ignore pattern" } : new List<string>()
        };
    }

    /// <summary>
    /// Validates ignore rules against a sample solution or project.
    /// </summary>
    /// <param name="solutionPath">Path to the solution for validation.</param>
    /// <param name="configuration">The configuration to validate.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task that represents the validation operation and contains the validation results.</returns>
    public async Task<IgnoreRuleValidationResult> ValidateIgnoreRulesAgainstSolutionAsync(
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

        _logger.LogInformation("Validating ignore rules against solution: {SolutionPath}", solutionPath);

        var validationResult = new IgnoreRuleValidationResult
        {
            SolutionPath = solutionPath,
            Configuration = configuration,
            ValidationResults = new List<RuleValidationResult>()
        };

        try
        {
            // Validate solution can be loaded
            var validationErrors = await _solutionAnalyzer.ValidateSolutionAsync(solutionPath, cancellationToken);
            if (validationErrors.Any())
            {
                validationResult.ValidationResults.Add(new RuleValidationResult
                {
                    ResultType = RuleValidationType.Error,
                    Message = $"Solution validation failed: {string.Join(", ", validationErrors)}",
                    Target = "Solution"
                });
            }

            // Get projects for pattern testing
            var projectPaths = await _solutionAnalyzer.GetSolutionProjectsAsync(solutionPath, cancellationToken);

            // Test file patterns against actual files
            foreach (var filePattern in configuration.IgnoreRules.FilePatterns.Where(p => !p.Include))
            {
                var patternTest = TestFilePatternAgainstSolution(filePattern, projectPaths, cancellationToken);
                validationResult.ValidationResults.Add(patternTest);
            }

            // Test project patterns against actual projects
            foreach (var projectPattern in configuration.IgnoreRules.ProjectPatterns.Where(p => !p.Include))
            {
                var patternTest = TestProjectPatternAgainstSolution(projectPattern, projectPaths);
                validationResult.ValidationResults.Add(patternTest);
            }

            _logger.LogInformation("Ignore rule validation completed with {ResultCount} validation results",
                validationResult.ValidationResults.Count);

            return validationResult;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to validate ignore rules against solution: {SolutionPath}", solutionPath);
            validationResult.ValidationResults.Add(new RuleValidationResult
            {
                ResultType = RuleValidationType.Error,
                Message = $"Validation failed: {ex.Message}",
                Target = "Validation Process"
            });

            return validationResult;
        }
    }

    /// <summary>
    /// Creates a configuration pipeline validation.
    /// </summary>
    /// <param name="configuration">The configuration to validate.</param>
    /// <returns>The configuration pipeline validation result.</returns>
    public ConfigurationPipelineValidationResult ValidateConfigurationPipeline(AnalysisConfiguration configuration)
    {
        if (configuration == null)
        {
            throw new ArgumentNullException(nameof(configuration));
        }

        _logger.LogDebug("Validating configuration pipeline");

        var result = new ConfigurationPipelineValidationResult
        {
            Configuration = configuration,
            PipelineValidations = new List<PipelineValidation>()
        };

        // Validate ignore rule engine integration
        var ignoreRuleWarnings = _ignoreRuleEngine.ValidateIgnoreRules(configuration.IgnoreRules).ToList();
        if (ignoreRuleWarnings.Any())
        {
            result.PipelineValidations.Add(new PipelineValidation
            {
                Component = "IgnoreRuleEngine",
                Status = PipelineValidationStatus.Warning,
                Messages = ignoreRuleWarnings
            });
        }
        else
        {
            result.PipelineValidations.Add(new PipelineValidation
            {
                Component = "IgnoreRuleEngine",
                Status = PipelineValidationStatus.Success,
                Messages = new List<string> { "Ignore rules validated successfully" }
            });
        }

        // Validate configuration loader integration
        var configValidationErrors = _configurationLoader.ValidateConfiguration(configuration);
        if (configValidationErrors.Any())
        {
            result.PipelineValidations.Add(new PipelineValidation
            {
                Component = "ConfigurationLoader",
                Status = PipelineValidationStatus.Error,
                Messages = configValidationErrors
            });
        }
        else
        {
            result.PipelineValidations.Add(new PipelineValidation
            {
                Component = "ConfigurationLoader",
                Status = PipelineValidationStatus.Success,
                Messages = new List<string> { "Configuration validated successfully" }
            });
        }

        // Validate effective rules
        var effectiveRules = _ignoreRuleEngine.GetEffectiveRules(configuration.IgnoreRules);
        if (effectiveRules.ResolvedConflicts.Any())
        {
            result.PipelineValidations.Add(new PipelineValidation
            {
                Component = "EffectiveRules",
                Status = PipelineValidationStatus.Warning,
                Messages = effectiveRules.ResolvedConflicts
            });
        }
        else
        {
            result.PipelineValidations.Add(new PipelineValidation
            {
                Component = "EffectiveRules",
                Status = PipelineValidationStatus.Success,
                Messages = new List<string> { "No rule conflicts detected" }
            });
        }

        // Determine overall status
        result.OverallStatus = result.PipelineValidations.Any(v => v.Status == PipelineValidationStatus.Error)
            ? PipelineValidationStatus.Error
            : result.PipelineValidations.Any(v => v.Status == PipelineValidationStatus.Warning)
                ? PipelineValidationStatus.Warning
                : PipelineValidationStatus.Success;

        return result;
    }

    /// <summary>
    /// Determines if a symbol is used through dependency injection.
    /// </summary>
    private async Task<bool> IsDependencyInjectionUsageAsync(ISymbol symbol, Compilation compilation)
    {
        // Check for common DI patterns
        var symbolName = symbol.Name;
        var containingType = symbol.ContainingType?.Name ?? string.Empty;

        // Check for common DI naming patterns
        var diPatterns = new[]
        {
            "Service", "Repository", "Factory", "Provider", "Handler", "Controller"
        };

        var isDIPattern = diPatterns.Any(pattern =>
            symbolName.EndsWith(pattern, StringComparison.OrdinalIgnoreCase) ||
            containingType.EndsWith(pattern, StringComparison.OrdinalIgnoreCase));

        if (isDIPattern)
        {
            // Additional checks could be performed here to verify actual DI usage
            // For now, we'll be conservative and assume it might be DI usage
            return true;
        }

        return false;
    }

    /// <summary>
    /// Tests a file pattern against actual solution files.
    /// </summary>
    private RuleValidationResult TestFilePatternAgainstSolution(
        FilePattern pattern,
        IEnumerable<string> projectPaths,
        CancellationToken cancellationToken)
    {
        var result = new RuleValidationResult
        {
            ResultType = RuleValidationType.Info,
            Target = $"FilePattern: {pattern.Pattern}",
            Message = $"Pattern '{pattern.Pattern}' of type '{pattern.Type}'"
        };

        var matchedFiles = new List<string>();

        foreach (var projectPath in projectPaths)
        {
            try
            {
                var projectDirectory = Path.GetDirectoryName(projectPath);
                if (string.IsNullOrEmpty(projectDirectory))
                    continue;

                // Get all C# files in the project
                var csFiles = Directory.GetFiles(projectDirectory, "*.cs", SearchOption.AllDirectories);

                foreach (var filePath in csFiles)
                {
                    var relativePath = Path.GetRelativePath(projectDirectory, filePath);

                    // Test pattern against file path
                    var patternTest = _ignoreRuleEngine.TestPattern(pattern, relativePath, null!);
                    if (patternTest.Matches)
                    {
                        matchedFiles.Add(relativePath);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to test file pattern against project: {ProjectPath}", projectPath);
            }
        }

        if (matchedFiles.Count == 0)
        {
            result.Message += " - No files matched";
            result.ResultType = RuleValidationType.Warning;
        }
        else
        {
            result.Message += $" - Matches {matchedFiles.Count} files";
            if (matchedFiles.Count <= 5)
            {
                result.Message += $": {string.Join(", ", matchedFiles)}";
            }
            else
            {
                result.Message += $": {string.Join(", ", matchedFiles.Take(5))} ...";
            }
        }

        return result;
    }

    /// <summary>
    /// Tests a project pattern against actual solution projects.
    /// </summary>
    private RuleValidationResult TestProjectPatternAgainstSolution(
        ProjectPattern pattern,
        IEnumerable<string> projectPaths)
    {
        var result = new RuleValidationResult
        {
            ResultType = RuleValidationType.Info,
            Target = $"ProjectPattern: {pattern.Pattern}",
            Message = $"Pattern '{pattern.Pattern}' of type '{pattern.Type}'"
        };

        var matchedProjects = new List<string>();

        foreach (var projectPath in projectPaths)
        {
            var projectName = Path.GetFileNameWithoutExtension(projectPath);

            // Test pattern against project name and path
            var nameTest = _ignoreRuleEngine.TestPattern(pattern, projectName, null!);
            var pathTest = _ignoreRuleEngine.TestPattern(pattern, projectPath, null!);

            if (nameTest.Matches || pathTest.Matches)
            {
                matchedProjects.Add(projectName);
            }
        }

        if (matchedProjects.Count == 0)
        {
            result.Message += " - No projects matched";
            result.ResultType = RuleValidationType.Warning;
        }
        else
        {
            result.Message += $" - Matches {matchedProjects.Count} projects: {string.Join(", ", matchedProjects)}";
        }

        return result;
    }
}

/// <summary>
/// Result of configuration integration.
/// </summary>
public class ConfigurationIntegrationResult
{
    /// <summary>
    /// Gets or sets whether the integration was successful.
    /// </summary>
    public bool Success { get; set; }

    /// <summary>
    /// Gets or sets the loaded configuration.
    /// </summary>
    public AnalysisConfiguration? Configuration { get; set; }

    /// <summary>
    /// Gets or sets the effective ignore rules.
    /// </summary>
    public EffectiveIgnoreRules? EffectiveIgnoreRules { get; set; }

    /// <summary>
    /// Gets or sets any errors that occurred.
    /// </summary>
    public List<string> Errors { get; set; } = new();

    /// <summary>
    /// Gets or sets any warnings that occurred.
    /// </summary>
    public List<string> Warnings { get; set; } = new();
}

/// <summary>
/// Result of applying ignore rules to a symbol.
/// </summary>
public class SymbolIgnoreResult
{
    /// <summary>
    /// Gets or sets the symbol that was analyzed.
    /// </summary>
    public ISymbol Symbol { get; set; } = null!;

    /// <summary>
    /// Gets or sets whether the symbol should be ignored.
    /// </summary>
    public bool ShouldIgnore { get; set; }

    /// <summary>
    /// Gets or sets the reasons why the symbol should be ignored.
    /// </summary>
    public List<string> Reasons { get; set; } = new();

    /// <summary>
    /// Gets or sets whether this is a reflection match.
    /// </summary>
    public bool IsReflectionMatch { get; set; }

    /// <summary>
    /// Gets or sets whether this is an attribute match.
    /// </summary>
    public bool IsAttributeMatch { get; set; }

    /// <summary>
    /// Gets or sets whether this is a dependency injection usage.
    /// </summary>
    public bool IsDIUsage { get; set; }
}

/// <summary>
/// Result of applying ignore rules to a file.
/// </summary>
public class FileIgnoreResult
{
    /// <summary>
    /// Gets or sets the document that was analyzed.
    /// </summary>
    public Document Document { get; set; } = null!;

    /// <summary>
    /// Gets or sets whether the file should be ignored.
    /// </summary>
    public bool ShouldIgnore { get; set; }

    /// <summary>
    /// Gets or sets the exclusion reason.
    /// </summary>
    public ExclusionReason ExclusionReason { get; set; }

    /// <summary>
    /// Gets or sets the reasons why the file should be ignored.
    /// </summary>
    public List<string> Reasons { get; set; } = new();
}

/// <summary>
/// Result of applying ignore rules to a project.
/// </summary>
public class ProjectIgnoreResult
{
    /// <summary>
    /// Gets or sets the project that was analyzed.
    /// </summary>
    public Project Project { get; set; } = null!;

    /// <summary>
    /// Gets or sets whether the project should be ignored.
    /// </summary>
    public bool ShouldIgnore { get; set; }

    /// <summary>
    /// Gets or sets the reasons why the project should be ignored.
    /// </summary>
    public List<string> Reasons { get; set; } = new();
}

/// <summary>
/// Result of validating ignore rules against a solution.
/// </summary>
public class IgnoreRuleValidationResult
{
    /// <summary>
    /// Gets or sets the solution path that was validated.
    /// </summary>
    public string SolutionPath { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the configuration that was validated.
    /// </summary>
    public AnalysisConfiguration Configuration { get; set; } = null!;

    /// <summary>
    /// Gets or sets the validation results.
    /// </summary>
    public List<RuleValidationResult> ValidationResults { get; set; } = new();
}

/// <summary>
/// Result of a single rule validation.
/// </summary>
public class RuleValidationResult
{
    /// <summary>
    /// Gets or sets the type of validation result.
    /// </summary>
    public RuleValidationType ResultType { get; set; }

    /// <summary>
    /// Gets or sets the target of the validation.
    /// </summary>
    public string Target { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the validation message.
    /// </summary>
    public string Message { get; set; } = string.Empty;
}

/// <summary>
/// Result of validating the configuration pipeline.
/// </summary>
public class ConfigurationPipelineValidationResult
{
    /// <summary>
    /// Gets or sets the configuration that was validated.
    /// </summary>
    public AnalysisConfiguration Configuration { get; set; } = null!;

    /// <summary>
    /// Gets or sets the overall validation status.
    /// </summary>
    public PipelineValidationStatus OverallStatus { get; set; }

    /// <summary>
    /// Gets or sets the individual component validations.
    /// </summary>
    public List<PipelineValidation> PipelineValidations { get; set; } = new();
}

/// <summary>
/// Result of validating a single pipeline component.
/// </summary>
public class PipelineValidation
{
    /// <summary>
    /// Gets or sets the component name.
    /// </summary>
    public string Component { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the validation status.
    /// </summary>
    public PipelineValidationStatus Status { get; set; }

    /// <summary>
    /// Gets or sets the validation messages.
    /// </summary>
    public List<string> Messages { get; set; } = new();
}

/// <summary>
/// Types of rule validation results.
/// </summary>
public enum RuleValidationType
{
    /// <summary>
    /// Informational result.
    /// </summary>
    Info,

    /// <summary>
    /// Warning result.
    /// </summary>
    Warning,

    /// <summary>
    /// Error result.
    /// </summary>
    Error
}

/// <summary>
/// Pipeline validation status.
/// </summary>
public enum PipelineValidationStatus
{
    /// <summary>
    /// Validation succeeded.
    /// </summary>
    Success,

    /// <summary>
    /// Validation succeeded with warnings.
    /// </summary>
    Warning,

    /// <summary>
    /// Validation failed.
    /// </summary>
    Error
}