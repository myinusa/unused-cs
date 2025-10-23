using System.Text.Json;
using Microsoft.Extensions.Logging;
using UnusedCodeAnalyzer.Core.Interfaces;
using UnusedCodeAnalyzer.Core.Models.Configuration;
using UnusedCodeAnalyzer.Core.Models.Enums;

namespace UnusedCodeAnalyzer.Core.Services.Configuration;

/// <summary>
/// Service for loading and managing analysis configuration from various sources.
/// </summary>
public class ConfigurationLoader : IConfigurationLoader
{
    private readonly ILogger<ConfigurationLoader> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="ConfigurationLoader"/> class.
    /// </summary>
    /// <param name="logger">The logger.</param>
    public ConfigurationLoader(ILogger<ConfigurationLoader> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Loads configuration from a file path.
    /// </summary>
    /// <param name="configurationPath">The path to the configuration file.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the loading operation and contains the loaded configuration.</returns>
    public async Task<AnalysisConfiguration> LoadConfigurationAsync(
        string configurationPath,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(configurationPath))
        {
            throw new ArgumentException("Configuration path cannot be null or empty.", nameof(configurationPath));
        }

        _logger.LogDebug("Loading configuration from: {ConfigurationPath}", configurationPath);

        if (!File.Exists(configurationPath))
        {
            _logger.LogWarning("Configuration file not found: {ConfigurationPath}. Using default configuration.", configurationPath);
            return CreateDefaultConfiguration();
        }

        try
        {
            var fileInfo = new FileInfo(configurationPath);
            var fileExtension = fileInfo.Extension.ToLowerInvariant();

            return fileExtension switch
            {
                ".json" => await LoadJsonConfigurationAsync(configurationPath, cancellationToken),
                ".unusedignore" => await LoadUnusedIgnoreConfigurationAsync(configurationPath, cancellationToken),
                _ => throw new NotSupportedException($"Configuration file format '{fileExtension}' is not supported.")
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load configuration from: {ConfigurationPath}", configurationPath);
            throw;
        }
    }

    /// <summary>
    /// Loads configuration from a solution directory, searching for standard configuration files.
    /// </summary>
    /// <param name="solutionDirectory">The directory containing the solution.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the loading operation and contains the loaded configuration.</returns>
    public async Task<AnalysisConfiguration> LoadConfigurationFromDirectoryAsync(
        string solutionDirectory,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(solutionDirectory))
        {
            throw new ArgumentException("Solution directory cannot be null or empty.", nameof(solutionDirectory));
        }

        if (!Directory.Exists(solutionDirectory))
        {
            throw new DirectoryNotFoundException($"Solution directory not found: {solutionDirectory}");
        }

        _logger.LogDebug("Loading configuration from directory: {SolutionDirectory}", solutionDirectory);

        var configFiles = GetStandardConfigurationFileNames()
            .Select(fileName => Path.Combine(solutionDirectory, fileName))
            .Where(File.Exists)
            .ToList();

        if (!configFiles.Any())
        {
            _logger.LogInformation("No configuration files found in directory: {SolutionDirectory}. Using default configuration.", solutionDirectory);
            return CreateDefaultConfiguration();
        }

        _logger.LogInformation("Found {ConfigFileCount} configuration files: {ConfigFiles}",
            configFiles.Count, string.Join(", ", configFiles.Select(Path.GetFileName)));

        return await LoadAndMergeConfigurationAsync(configFiles, cancellationToken);
    }

    /// <summary>
    /// Loads configuration from multiple sources in order of precedence.
    /// </summary>
    /// <param name="configurationPaths">The paths to configuration files, in order of precedence.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the loading operation and contains the merged configuration.</returns>
    public async Task<AnalysisConfiguration> LoadAndMergeConfigurationAsync(
        IEnumerable<string> configurationPaths,
        CancellationToken cancellationToken = default)
    {
        if (configurationPaths == null)
        {
            throw new ArgumentNullException(nameof(configurationPaths));
        }

        var paths = configurationPaths.ToList();
        if (!paths.Any())
        {
            return CreateDefaultConfiguration();
        }

        _logger.LogDebug("Loading and merging {ConfigFileCount} configuration files", paths.Count);

        var configurations = new List<AnalysisConfiguration>();

        foreach (var configPath in paths)
        {
            try
            {
                var config = await LoadConfigurationAsync(configPath, cancellationToken);
                configurations.Add(config);
                _logger.LogDebug("Successfully loaded configuration: {ConfigPath}", configPath);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to load configuration file: {ConfigPath}. Skipping.", configPath);
            }
        }

        if (!configurations.Any())
        {
            _logger.LogWarning("No configuration files could be loaded. Using default configuration.");
            return CreateDefaultConfiguration();
        }

        return MergeConfigurations(configurations.ToArray());
    }

    /// <summary>
    /// Saves configuration to a file.
    /// </summary>
    /// <param name="configuration">The configuration to save.</param>
    /// <param name="configurationPath">The path where the configuration should be saved.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the saving operation.</returns>
    public async Task SaveConfigurationAsync(
        AnalysisConfiguration configuration,
        string configurationPath,
        CancellationToken cancellationToken = default)
    {
        if (configuration == null)
        {
            throw new ArgumentNullException(nameof(configuration));
        }

        if (string.IsNullOrWhiteSpace(configurationPath))
        {
            throw new ArgumentException("Configuration path cannot be null or empty.", nameof(configurationPath));
        }

        _logger.LogDebug("Saving configuration to: {ConfigurationPath}", configurationPath);

        try
        {
            // Validate configuration before saving
            var validationErrors = ValidateConfiguration(configuration);
            if (validationErrors.Any())
            {
                throw new InvalidOperationException($"Configuration validation failed: {string.Join(", ", validationErrors)}");
            }

            var fileInfo = new FileInfo(configurationPath);
            var fileExtension = fileInfo.Extension.ToLowerInvariant();

            // Ensure directory exists
            var directory = Path.GetDirectoryName(configurationPath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            switch (fileExtension)
            {
                case ".json":
                    await SaveJsonConfigurationAsync(configuration, configurationPath, cancellationToken);
                    break;
                case ".unusedignore":
                    await SaveUnusedIgnoreConfigurationAsync(configuration, configurationPath, cancellationToken);
                    break;
                default:
                    throw new NotSupportedException($"Configuration file format '{fileExtension}' is not supported.");
            }

            _logger.LogInformation("Successfully saved configuration to: {ConfigurationPath}", configurationPath);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to save configuration to: {ConfigurationPath}", configurationPath);
            throw;
        }
    }

    /// <summary>
    /// Validates a configuration object.
    /// </summary>
    /// <param name="configuration">The configuration to validate.</param>
    /// <returns>A list of validation errors, empty if valid.</returns>
    public List<string> ValidateConfiguration(AnalysisConfiguration configuration)
    {
        if (configuration == null)
        {
            return new List<string> { "Configuration cannot be null." };
        }

        var errors = new List<string>();

        // Validate IgnoreConfiguration
        if (configuration.IgnoreRules == null)
        {
            errors.Add("IgnoreRules configuration cannot be null.");
        }
        else
        {
            // Validate file patterns
            if (configuration.IgnoreRules.FilePatterns == null)
            {
                errors.Add("FilePatterns in IgnoreRules cannot be null.");
            }
            else
            {
                for (int i = 0; i < configuration.IgnoreRules.FilePatterns.Count; i++)
                {
                    var pattern = configuration.IgnoreRules.FilePatterns[i];
                    if (string.IsNullOrWhiteSpace(pattern.Pattern))
                    {
                        errors.Add($"FilePattern[{i}] pattern cannot be null or empty.");
                    }
                }
            }

            // Validate symbol patterns
            if (configuration.IgnoreRules.SymbolPatterns == null)
            {
                errors.Add("SymbolPatterns in IgnoreRules cannot be null.");
            }
            else
            {
                for (int i = 0; i < configuration.IgnoreRules.SymbolPatterns.Count; i++)
                {
                    var pattern = configuration.IgnoreRules.SymbolPatterns[i];
                    if (string.IsNullOrWhiteSpace(pattern.Pattern))
                    {
                        errors.Add($"SymbolPattern[{i}] pattern cannot be null or empty.");
                    }
                }
            }
        }

        // Validate AnalysisOptions
        if (configuration.Options == null)
        {
            errors.Add("AnalysisOptions configuration cannot be null.");
        }
        else
        {
            if (configuration.Options.MinimumConfidenceLevel < ConfidenceLevel.Low ||
                configuration.Options.MinimumConfidenceLevel > ConfidenceLevel.High)
            {
                errors.Add("MinimumConfidenceLevel must be a valid ConfidenceLevel value.");
            }
        }

        // Validate OutputConfiguration
        if (configuration.Output == null)
        {
            errors.Add("Output configuration cannot be null.");
        }
        else
        {
            if (configuration.Output.PrimaryFormat < OutputFormat.Console ||
                configuration.Output.PrimaryFormat > OutputFormat.Markdown)
            {
                errors.Add("PrimaryFormat must be a valid OutputFormat value.");
            }
        }

        // Validate PerformanceConfiguration
        if (configuration.Performance == null)
        {
            errors.Add("Performance configuration cannot be null.");
        }
        else
        {
            if (configuration.Performance.MaxDegreeOfParallelism <= 0)
            {
                errors.Add("MaxDegreeOfParallelism must be greater than 0.");
            }

            if (configuration.Performance.CacheExpirationMinutes <= 0)
            {
                errors.Add("CacheExpirationMinutes must be greater than 0.");
            }
        }

        return errors;
    }

    /// <summary>
    /// Merges multiple configurations, with later configurations taking precedence.
    /// </summary>
    /// <param name="configurations">The configurations to merge, in order of precedence.</param>
    /// <returns>The merged configuration.</returns>
    public AnalysisConfiguration MergeConfigurations(params AnalysisConfiguration[] configurations)
    {
        if (configurations == null || !configurations.Any())
        {
            return CreateDefaultConfiguration();
        }

        _logger.LogDebug("Merging {ConfigurationCount} configurations", configurations.Length);

        // Start with a default configuration
        var merged = CreateDefaultConfiguration();

        // Apply each configuration in order (later ones override earlier ones)
        foreach (var config in configurations)
        {
            if (config == null) continue;

            // Merge IgnoreConfiguration
            if (config.IgnoreRules != null)
            {
                merged.IgnoreRules.FilePatterns.AddRange(config.IgnoreRules.FilePatterns);
                merged.IgnoreRules.SymbolPatterns.AddRange(config.IgnoreRules.SymbolPatterns);
                merged.IgnoreRules.ProjectPatterns.AddRange(config.IgnoreRules.ProjectPatterns);
                merged.IgnoreRules.ReflectionPatterns.AddRange(config.IgnoreRules.ReflectionPatterns);
                merged.IgnoreRules.AttributePatterns.AddRange(config.IgnoreRules.AttributePatterns);
            }

            // Merge AnalysisOptions
            if (config.Options != null)
            {
                if (config.Options.ExcludeTestProjects.HasValue)
                    merged.Options.ExcludeTestProjects = config.Options.ExcludeTestProjects.Value;

                if (config.Options.ExcludeGeneratedCode.HasValue)
                    merged.Options.ExcludeGeneratedCode = config.Options.ExcludeGeneratedCode.Value;

                if (config.Options.MinimumConfidenceLevel != ConfidenceLevel.Medium)
                    merged.Options.MinimumConfidenceLevel = config.Options.MinimumConfidenceLevel;
            }

            // Merge OutputConfiguration
            if (config.Output != null)
            {
                if (config.Output.PrimaryFormat != OutputFormat.Console)
                    merged.Output.PrimaryFormat = config.Output.PrimaryFormat;

                if (!string.IsNullOrWhiteSpace(config.Output.OutputFilePath))
                    merged.Output.OutputFilePath = config.Output.OutputFilePath;

                if (config.Output.Verbose.HasValue)
                    merged.Output.Verbose = config.Output.Verbose.Value;

                if (config.Output.Quiet.HasValue)
                    merged.Output.Quiet = config.Output.Quiet.Value;
            }

            // Merge PerformanceConfiguration
            if (config.Performance != null)
            {
                if (config.Performance.MaxDegreeOfParallelism > 0)
                    merged.Performance.MaxDegreeOfParallelism = config.Performance.MaxDegreeOfParallelism;

                if (config.Performance.EnableParallelProcessing.HasValue)
                    merged.Performance.EnableParallelProcessing = config.Performance.EnableParallelProcessing.Value;

                if (config.Performance.CacheExpirationMinutes > 0)
                    merged.Performance.CacheExpirationMinutes = config.Performance.CacheExpirationMinutes;
            }
        }

        return merged;
    }

    /// <summary>
    /// Creates a default configuration for the specified environment.
    /// </summary>
    /// <param name="environment">The target environment (e.g., "development", "production").</param>
    /// <returns>A default configuration for the environment.</returns>
    public AnalysisConfiguration CreateDefaultConfiguration(string environment = "default")
    {
        _logger.LogDebug("Creating default configuration for environment: {Environment}", environment);

        return new AnalysisConfiguration
        {
            IgnoreRules = new IgnoreConfiguration
            {
                FilePatterns = new List<FilePattern>
                {
                    new() { Pattern = "**/*.g.cs", Type = PatternType.Glob, Include = false, Description = "Generated files" },
                    new() { Pattern = "**/obj/**", Type = PatternType.Glob, Include = false, Description = "Build output" },
                    new() { Pattern = "**/bin/**", Type = PatternType.Glob, Include = false, Description = "Build output" }
                },
                SymbolPatterns = new List<SymbolPattern>(),
                ProjectPatterns = new List<ProjectPattern>(),
                ReflectionPatterns = new List<ReflectionPattern>(),
                AttributePatterns = new List<AttributePattern>()
            },
            Options = new AnalysisOptions
            {
                ExcludeTestProjects = false,
                ExcludeGeneratedCode = true,
                MinimumConfidenceLevel = ConfidenceLevel.Medium,
                AnalyzeGeneratedCode = false,
                IncludeImplicitUsages = false
            },
            Output = new OutputConfiguration
            {
                PrimaryFormat = OutputFormat.Console,
                Verbose = false,
                Quiet = false,
                ShowProgress = true,
                IncludeDetails = true,
                IncludeWarnings = true
            },
            Performance = new PerformanceConfiguration
            {
                MaxDegreeOfParallelism = Environment.ProcessorCount,
                EnableParallelProcessing = true,
                CacheExpirationMinutes = 60,
                MaxMemoryUsageMB = 2048,
                EnableIncrementalAnalysis = true
            }
        };
    }

    /// <summary>
    /// Gets the standard configuration file names searched for in a directory.
    /// </summary>
    /// <returns>A list of configuration file names in order of precedence.</returns>
    public IEnumerable<string> GetStandardConfigurationFileNames()
    {
        return new[]
        {
            ".unusedignore",
            "unused-code.json",
            "unused-code.config.json",
            ".unused-code.json"
        };
    }

    /// <summary>
    /// Loads configuration from a JSON file.
    /// </summary>
    private async Task<AnalysisConfiguration> LoadJsonConfigurationAsync(
        string filePath,
        CancellationToken cancellationToken)
    {
        _logger.LogDebug("Loading JSON configuration from: {FilePath}", filePath);

        var json = await File.ReadAllTextAsync(filePath, cancellationToken);

        var options = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            WriteIndented = true,
            Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() }
        };

        var configuration = JsonSerializer.Deserialize<AnalysisConfiguration>(json, options);

        if (configuration == null)
        {
            throw new InvalidOperationException("Failed to deserialize configuration from JSON.");
        }

        return configuration;
    }

    /// <summary>
    /// Loads configuration from a .unusedignore file.
    /// </summary>
    private async Task<AnalysisConfiguration> LoadUnusedIgnoreConfigurationAsync(
        string filePath,
        CancellationToken cancellationToken)
    {
        _logger.LogDebug("Loading .unusedignore configuration from: {FilePath}", filePath);

        var lines = await File.ReadAllLinesAsync(filePath, cancellationToken);
        var configuration = CreateDefaultConfiguration();

        foreach (var line in lines)
        {
            var trimmedLine = line.Trim();

            // Skip empty lines and comments
            if (string.IsNullOrWhiteSpace(trimmedLine) || trimmedLine.StartsWith("#"))
                continue;

            // Parse file patterns (simplified - full parsing would be in IgnoreFileParser)
            if (trimmedLine.Contains("/"))
            {
                configuration.IgnoreRules.FilePatterns.Add(new FilePattern
                {
                    Pattern = trimmedLine,
                    Type = PatternType.Glob,
                    Include = false,
                    Description = "From .unusedignore file"
                });
            }
            else
            {
                // Assume symbol pattern if no path separators
                configuration.IgnoreRules.SymbolPatterns.Add(new SymbolPattern
                {
                    Pattern = trimmedLine,
                    Description = "From .unusedignore file"
                });
            }
        }

        return configuration;
    }

    /// <summary>
    /// Saves configuration to a JSON file.
    /// </summary>
    private async Task SaveJsonConfigurationAsync(
        AnalysisConfiguration configuration,
        string filePath,
        CancellationToken cancellationToken)
    {
        _logger.LogDebug("Saving JSON configuration to: {FilePath}", filePath);

        var options = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            WriteIndented = true,
            Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() }
        };

        var json = JsonSerializer.Serialize(configuration, options);
        await File.WriteAllTextAsync(filePath, json, cancellationToken);
    }

    /// <summary>
    /// Saves configuration to a .unusedignore file.
    /// </summary>
    private async Task SaveUnusedIgnoreConfigurationAsync(
        AnalysisConfiguration configuration,
        string filePath,
        CancellationToken cancellationToken)
    {
        _logger.LogDebug("Saving .unusedignore configuration to: {FilePath}", filePath);

        var lines = new List<string> { "# Unused Code Analyzer Configuration" };

        // Add file patterns
        if (configuration.IgnoreRules.FilePatterns?.Any() == true)
        {
            lines.Add("# File Patterns");
            foreach (var pattern in configuration.IgnoreRules.FilePatterns.Where(p => !p.Include))
            {
                lines.Add($"# {pattern.Description}");
                lines.Add(pattern.Pattern);
            }
        }

        // Add symbol patterns
        if (configuration.IgnoreRules.SymbolPatterns?.Any() == true)
        {
            lines.Add("# Symbol Patterns");
            foreach (var pattern in configuration.IgnoreRules.SymbolPatterns)
            {
                lines.Add($"# {pattern.Description}");
                lines.Add(pattern.Pattern);
            }
        }

        await File.WriteAllLinesAsync(filePath, lines, cancellationToken);
    }
}