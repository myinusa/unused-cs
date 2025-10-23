using UnusedCodeAnalyzer.Core.Models.Configuration;

namespace UnusedCodeAnalyzer.Core.Interfaces;

/// <summary>
/// Interface for loading and managing analysis configuration.
/// </summary>
public interface IConfigurationLoader
{
    /// <summary>
    /// Loads configuration from a file path.
    /// </summary>
    /// <param name="configurationPath">The path to the configuration file.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the loading operation and contains the loaded configuration.</returns>
    Task<AnalysisConfiguration> LoadConfigurationAsync(
        string configurationPath,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Loads configuration from a solution directory, searching for standard configuration files.
    /// </summary>
    /// <param name="solutionDirectory">The directory containing the solution.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the loading operation and contains the loaded configuration.</returns>
    Task<AnalysisConfiguration> LoadConfigurationFromDirectoryAsync(
        string solutionDirectory,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Loads configuration from multiple sources in order of precedence.
    /// </summary>
    /// <param name="configurationPaths">The paths to configuration files, in order of precedence.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the loading operation and contains the merged configuration.</returns>
    Task<AnalysisConfiguration> LoadAndMergeConfigurationAsync(
        IEnumerable<string> configurationPaths,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Saves configuration to a file.
    /// </summary>
    /// <param name="configuration">The configuration to save.</param>
    /// <param name="configurationPath">The path where the configuration should be saved.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the saving operation.</returns>
    Task SaveConfigurationAsync(
        AnalysisConfiguration configuration,
        string configurationPath,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Validates a configuration object.
    /// </summary>
    /// <param name="configuration">The configuration to validate.</param>
    /// <returns>A list of validation errors, empty if valid.</returns>
    List<string> ValidateConfiguration(AnalysisConfiguration configuration);

    /// <summary>
    /// Merges multiple configurations, with later configurations taking precedence.
    /// </summary>
    /// <param name="configurations">The configurations to merge, in order of precedence.</param>
    /// <returns>The merged configuration.</returns>
    AnalysisConfiguration MergeConfigurations(params AnalysisConfiguration[] configurations);

    /// <summary>
    /// Creates a default configuration for the specified environment.
    /// </summary>
    /// <param name="environment">The target environment (e.g., "development", "production").</param>
    /// <returns>A default configuration for the environment.</returns>
    AnalysisConfiguration CreateDefaultConfiguration(string environment = "default");

    /// <summary>
    /// Gets the standard configuration file names searched for in a directory.
    /// </summary>
    /// <returns>A list of configuration file names in order of precedence.</returns>
    IEnumerable<string> GetStandardConfigurationFileNames();
}