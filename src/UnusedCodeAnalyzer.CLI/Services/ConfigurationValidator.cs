using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using UnusedCodeAnalyzer.Core.Models.Configuration;
using UnusedCodeAnalyzer.Core.Models.Enums;
using UnusedCodeAnalyzer.Common.ErrorHandling;
using UnusedCodeAnalyzer.Common.Logging;
using UnusedCodeAnalyzer.Common.Validation;

namespace UnusedCodeAnalyzer.CLI.Services;

/// <summary>
/// Provides validation for CLI configuration and command-line arguments.
/// Implements T123 - Create configuration validation helper.
/// </summary>
public class ConfigurationValidator
{
    private readonly ILogger<ConfigurationValidator> _logger;
    private readonly ValidationEngine _validationEngine;

    /// <summary>
    /// Initializes a new instance of the <see cref="ConfigurationValidator"/> class.
    /// </summary>
    /// <param name="logger">The logger.</param>
    /// <param name="validationEngine">The validation engine.</param>
    public ConfigurationValidator(ILogger<ConfigurationValidator> logger, ValidationEngine validationEngine)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _validationEngine = validationEngine ?? throw new ArgumentNullException(nameof(validationEngine));
    }

    /// <summary>
    /// Validates the complete CLI configuration.
    /// </summary>
    /// <param name="configuration">The configuration to validate.</param>
    /// <returns>The validation result.</returns>
    public ConfigurationValidationResult ValidateConfiguration(AnalysisConfiguration configuration)
    {
        if (configuration == null)
            throw new ArgumentNullException(nameof(configuration));

        var result = new ConfigurationValidationResult();
        var errors = new List<string>();
        var warnings = new List<string>();

        try
        {
            _logger.LogDebug("Validating analysis configuration");

            // Validate basic configuration structure
            ValidateBasicConfiguration(configuration, errors, warnings);

            // Validate ignore rules
            ValidateIgnoreRules(configuration.IgnoreRules, errors, warnings);

            // Validate analysis options
            ValidateAnalysisOptions(configuration.Options, errors, warnings);

            // Validate output configuration
            ValidateOutputConfiguration(configuration.Output, errors, warnings);

            // Validate performance configuration
            ValidatePerformanceConfiguration(configuration.Performance, errors, warnings);

            // Use validation engine for comprehensive validation
            var validationResult = _validationEngine.Validate(configuration);
            if (!validationResult.IsValid)
            {
                errors.AddRange(validationResult.Errors.Select(e => e.Message));
                // Filter warnings from errors (ValidationError has Severity property)
                var warningMessages = validationResult.Errors
                    .Where(e => e.Severity == ValidationSeverity.Warning)
                    .Select(w => w.Message);
                warnings.AddRange(warningMessages);
            }

            result.IsValid = errors.Count == 0;
            result.Errors = errors;
            result.Warnings = warnings;

            if (result.IsValid)
            {
                _logger.LogInformation("Configuration validation passed with {WarningCount} warnings", warnings.Count);
            }
            else
            {
                _logger.LogWarning("Configuration validation failed with {ErrorCount} errors and {WarningCount} warnings",
                    errors.Count, warnings.Count);
            }

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during configuration validation");
            errors.Add($"Configuration validation failed: {ex.Message}");

            return new ConfigurationValidationResult
            {
                IsValid = false,
                Errors = errors,
                Warnings = warnings,
                Exception = ex
            };
        }
    }

    /// <summary>
    /// Validates command-line arguments.
    /// </summary>
    /// <param name="solutionPath">The solution path to validate.</param>
    /// <param name="configPath">Optional configuration file path.</param>
    /// <param name="outputPath">Optional output file path.</param>
    /// <param name="outputFormat">Optional output format.</param>
    /// <returns>The validation result.</returns>
    public ArgumentsValidationResult ValidateArguments(
        string solutionPath,
        string? configPath = null,
        string? outputPath = null,
        string? outputFormat = null)
    {
        var result = new ArgumentsValidationResult();
        var errors = new List<string>();
        var warnings = new List<string>();

        try
        {
            _logger.LogDebug("Validating command-line arguments");

            // Validate solution path
            ValidateSolutionPath(solutionPath, errors, warnings);

            // Validate configuration path if provided
            if (!string.IsNullOrEmpty(configPath))
            {
                ValidateConfigurationPath(configPath, errors, warnings);
            }

            // Validate output path if provided
            if (!string.IsNullOrEmpty(outputPath))
            {
                ValidateOutputPath(outputPath, errors, warnings);
            }

            // Validate output format if provided
            if (!string.IsNullOrEmpty(outputFormat))
            {
                ValidateOutputFormat(outputFormat, errors, warnings);
            }

            result.IsValid = errors.Count == 0;
            result.Errors = errors;
            result.Warnings = warnings;

            if (result.IsValid)
            {
                _logger.LogInformation("Arguments validation passed with {WarningCount} warnings", warnings.Count);
            }
            else
            {
                _logger.LogWarning("Arguments validation failed with {ErrorCount} errors and {WarningCount} warnings",
                    errors.Count, warnings.Count);
            }

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during arguments validation");
            errors.Add($"Arguments validation failed: {ex.Message}");

            return new ArgumentsValidationResult
            {
                IsValid = false,
                Errors = errors,
                Warnings = warnings,
                Exception = ex
            };
        }
    }

    /// <summary>
    /// Validates that a file path exists and is accessible.
    /// </summary>
    /// <param name="filePath">The file path to validate.</param>
    /// <param name="fileType">Description of the file type for error messages.</param>
    /// <returns>The validation result.</returns>
    public FileValidationResult ValidateFileExists(string filePath, string fileType)
    {
        if (string.IsNullOrEmpty(filePath))
        {
            return new FileValidationResult
            {
                IsValid = false,
                ErrorMessage = $"{fileType} path cannot be empty"
            };
        }

        try
        {
            if (!File.Exists(filePath))
            {
                return new FileValidationResult
                {
                    IsValid = false,
                    ErrorMessage = $"{fileType} file not found: {filePath}",
                    SuggestedAction = "Verify the file path is correct and the file exists"
                };
            }

            // Check if file is accessible
            using var stream = File.OpenRead(filePath);

            return new FileValidationResult
            {
                IsValid = true,
                FileSize = stream.Length,
                LastModified = File.GetLastWriteTime(filePath)
            };
        }
        catch (UnauthorizedAccessException)
        {
            return new FileValidationResult
            {
                IsValid = false,
                ErrorMessage = $"Access denied to {fileType} file: {filePath}",
                SuggestedAction = "Check file permissions and try running with appropriate privileges"
            };
        }
        catch (Exception ex)
        {
            return new FileValidationResult
            {
                IsValid = false,
                ErrorMessage = $"Error accessing {fileType} file: {ex.Message}",
                SuggestedAction = "Ensure the file is not locked by another process"
            };
        }
    }

    /// <summary>
    /// Validates that a directory exists and is writable.
    /// </summary>
    /// <param name="directoryPath">The directory path to validate.</param>
    /// <param name="directoryType">Description of the directory type for error messages.</param>
    /// <returns>The validation result.</returns>
    public DirectoryValidationResult ValidateDirectoryExists(string directoryPath, string directoryType)
    {
        if (string.IsNullOrEmpty(directoryPath))
        {
            return new DirectoryValidationResult
            {
                IsValid = false,
                ErrorMessage = $"{directoryType} path cannot be empty"
            };
        }

        try
        {
            if (!Directory.Exists(directoryPath))
            {
                return new DirectoryValidationResult
                {
                    IsValid = false,
                    ErrorMessage = $"{directoryType} directory not found: {directoryPath}",
                    SuggestedAction = "Create the directory or verify the path is correct"
                };
            }

            // Check if directory is writable
            var testFile = Path.Combine(directoryPath, $"unused-cs-test-{Guid.NewGuid()}.tmp");
            try
            {
                File.WriteAllText(testFile, "test");
                File.Delete(testFile);
            }
            catch (UnauthorizedAccessException)
            {
                return new DirectoryValidationResult
                {
                    IsValid = false,
                    ErrorMessage = $"No write permission to {directoryType} directory: {directoryPath}",
                    SuggestedAction = "Check directory permissions or choose a different location"
                };
            }

            return new DirectoryValidationResult
            {
                IsValid = true,
                FreeSpace = GetDirectoryFreeSpace(directoryPath)
            };
        }
        catch (Exception ex)
        {
            return new DirectoryValidationResult
            {
                IsValid = false,
                ErrorMessage = $"Error accessing {directoryType} directory: {ex.Message}",
                SuggestedAction = "Ensure the directory is accessible and not locked"
            };
        }
    }

    /// <summary>
    /// Validates .unusedignore file syntax and content.
    /// </summary>
    /// <param name="ignoreFilePath">Path to the .unusedignore file.</param>
    /// <returns>The validation result.</returns>
    public IgnoreFileValidationResult ValidateIgnoreFile(string ignoreFilePath)
    {
        var result = new IgnoreFileValidationResult();

        try
        {
            if (!File.Exists(ignoreFilePath))
            {
                return new IgnoreFileValidationResult
                {
                    IsValid = false,
                    ErrorMessage = "Ignore file not found",
                    SuggestedAction = "Create a .unusedignore file or remove the --config option"
                };
            }

            var lines = File.ReadAllLines(ignoreFilePath);
            var errors = new List<string>();
            var warnings = new List<string>();
            var validPatterns = new List<string>();

            foreach (var (line, lineNumber) in lines.Select((line, i) => (line, i + 1)))
            {
                // Skip empty lines and comments
                if (string.IsNullOrWhiteSpace(line) || line.TrimStart().StartsWith('#'))
                    continue;

                // Validate pattern syntax
                var validation = ValidateIgnorePattern(line.Trim());
                if (validation.IsValid)
                {
                    validPatterns.Add(line.Trim());
                }
                else
                {
                    errors.Add($"Line {lineNumber}: {validation.ErrorMessage}");
                }
            }

            result.IsValid = errors.Count == 0;
            result.Errors = errors;
            result.Warnings = warnings;
            result.ValidPatterns = validPatterns;
            result.TotalPatterns = validPatterns.Count;

            return result;
        }
        catch (Exception ex)
        {
            return new IgnoreFileValidationResult
            {
                IsValid = false,
                ErrorMessage = $"Error reading ignore file: {ex.Message}",
                SuggestedAction = "Ensure the file is accessible and has valid syntax"
            };
        }
    }

    private void ValidateBasicConfiguration(AnalysisConfiguration config, List<string> errors, List<string> warnings)
    {
        if (config.IgnoreRules == null)
        {
            errors.Add("Ignore rules configuration is required");
        }

        if (config.Options == null)
        {
            errors.Add("Analysis options configuration is required");
        }

        if (config.Output == null)
        {
            warnings.Add("Output configuration not specified, using defaults");
        }

        if (config.Performance == null)
        {
            warnings.Add("Performance configuration not specified, using defaults");
        }
    }

    private void ValidateIgnoreRules(IgnoreConfiguration ignoreRules, List<string> errors, List<string> warnings)
    {
        if (ignoreRules.FilePatterns?.Count > 100)
        {
            warnings.Add($"Large number of file patterns ({ignoreRules.FilePatterns.Count}) may impact performance");
        }

        if (ignoreRules.SymbolPatterns?.Count > 100)
        {
            warnings.Add($"Large number of symbol patterns ({ignoreRules.SymbolPatterns.Count}) may impact performance");
        }

        // Validate pattern syntax
        var patternErrors = new List<string>();
        if (ignoreRules.FilePatterns != null)
        {
            foreach (var pattern in ignoreRules.FilePatterns)
            {
                var validation = ValidateIgnorePattern(pattern.Pattern);
                if (!validation.IsValid)
                {
                    patternErrors.Add($"Invalid file pattern: {pattern.Pattern} - {validation.ErrorMessage}");
                }
            }
        }

        errors.AddRange(patternErrors);
    }

    private void ValidateAnalysisOptions(AnalysisOptions options, List<string> errors, List<string> warnings)
    {
        // AnalysisOptions doesn't have MaxProjectsToAnalyze or MaxFileSizeBytes
        // We'll validate the available properties

        if (options.MaxFileSizeBytes > 100 * 1024 * 1024) // 100MB - if this property exists
        {
            warnings.Add("Large MaxFileSizeBytes may impact memory usage");
        }

        // Validate boolean combinations
        if (options.ExcludeTestProjects && options.IncludeTests)
        {
            warnings.Add("Both IncludeTests and ExcludeTestProjects are set to true");
        }

        if (options.ExcludeGeneratedCode && options.AnalyzeGeneratedCode)
        {
            warnings.Add("Both AnalyzeGeneratedCode and ExcludeGeneratedCode are set to true");
        }
    }

    private void ValidateOutputConfiguration(OutputConfiguration output, List<string> errors, List<string> warnings)
    {
        var allFormats = output.GetAllFormats();
        if (allFormats.Count == 1 && allFormats[0] == OutputFormat.Console)
        {
            warnings.Add("No output formats specified, will use console output only");
            return;
        }

        var validFormats = new[] { OutputFormat.Console, OutputFormat.Json, OutputFormat.Csv, OutputFormat.Xml, OutputFormat.Markdown };
        var invalidFormats = allFormats
            .Where(format => !validFormats.Contains(format))
            .ToList();

        if (invalidFormats.Count > 0)
        {
            errors.Add($"Invalid output formats: {string.Join(", ", invalidFormats)}");
        }

        if (!string.IsNullOrEmpty(output.OutputFilePath))
        {
            var directory = Path.GetDirectoryName(output.OutputFilePath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                errors.Add($"Output directory does not exist: {directory}");
            }
        }
    }

    private static void ValidatePerformanceConfiguration(PerformanceConfiguration performance, List<string> errors, List<string> warnings)
    {
        if (performance.MaxMemoryUsageMB < 64)
        {
            warnings.Add("Low MaxMemoryUsageMB may cause performance issues");
        }

        if (performance.MaxMemoryUsageMB > 8192) // 8GB
        {
            warnings.Add("High MaxMemoryUsageMB may cause system instability");
        }

        if (performance.MaxDegreeOfParallelism < 1)
        {
            errors.Add("MaxDegreeOfParallelism must be at least 1");
        }

        if (performance.MaxDegreeOfParallelism > Environment.ProcessorCount * 2)
        {
            warnings.Add($"High MaxDegreeOfParallelism ({performance.MaxDegreeOfParallelism}) may exceed system capabilities");
        }
    }

    private void ValidateSolutionPath(string solutionPath, List<string> errors, List<string> warnings)
    {
        if (string.IsNullOrEmpty(solutionPath))
        {
            errors.Add("Solution path is required");
            return;
        }

        var fileValidation = ValidateFileExists(solutionPath, "Solution");
        if (!fileValidation.IsValid)
        {
            errors.Add(fileValidation.ErrorMessage);
        }

        if (!solutionPath.EndsWith(".sln", StringComparison.OrdinalIgnoreCase))
        {
            warnings.Add("Solution path should typically end with .sln extension");
        }
    }

    private void ValidateConfigurationPath(string configPath, List<string> errors, List<string> warnings)
    {
        var fileValidation = ValidateFileExists(configPath, "Configuration");
        if (!fileValidation.IsValid)
        {
            errors.Add(fileValidation.ErrorMessage);
        }

        if (!configPath.EndsWith(".unusedignore", StringComparison.OrdinalIgnoreCase))
        {
            warnings.Add("Configuration file should typically be a .unusedignore file");
        }
    }

    private void ValidateOutputPath(string outputPath, List<string> errors, List<string> warnings)
    {
        try
        {
            var directory = Path.GetDirectoryName(outputPath);
            if (!string.IsNullOrEmpty(directory))
            {
                var dirValidation = ValidateDirectoryExists(directory, "Output");
                if (!dirValidation.IsValid)
                {
                    errors.Add(dirValidation.ErrorMessage);
                }
            }

            // Check if we can write to the output location
            using var testStream = File.Create(outputPath);
            testStream.Dispose();
            File.Delete(outputPath);
        }
        catch (Exception ex)
        {
            errors.Add($"Cannot write to output path: {ex.Message}");
        }
    }

    private static void ValidateOutputFormat(string outputFormat, List<string> errors, List<string> warnings)
    {
        var validFormats = new[] { "json", "csv", "xml", "markdown" };

        if (!validFormats.Contains(outputFormat.ToLowerInvariant()))
        {
            errors.Add($"Invalid output format: {outputFormat}. Valid formats are: {string.Join(", ", validFormats)}");
        }
    }

    private static PatternValidationResult ValidateIgnorePattern(string pattern)
    {
        try
        {
            // Basic pattern validation - could be enhanced with regex compilation
            if (string.IsNullOrEmpty(pattern))
            {
                return new PatternValidationResult
                {
                    IsValid = false,
                    ErrorMessage = "Pattern cannot be empty"
                };
            }

            // Check for invalid characters that could cause issues
            var invalidChars = new[] { '<', '>', ':', '"', '|', '?', '*' };
            if (pattern.IndexOfAny(invalidChars) >= 0 && !pattern.StartsWith("regex:"))
            {
                return new PatternValidationResult
                {
                    IsValid = false,
                    ErrorMessage = "Pattern contains invalid characters"
                };
            }

            return new PatternValidationResult { IsValid = true };
        }
        catch (Exception ex)
        {
            return new PatternValidationResult
            {
                IsValid = false,
                ErrorMessage = ex.Message
            };
        }
    }

    private static long GetDirectoryFreeSpace(string directoryPath)
    {
        try
        {
            var driveInfo = new DriveInfo(Path.GetPathRoot(directoryPath) ?? directoryPath);
            return driveInfo.AvailableFreeSpace;
        }
        catch
        {
            return -1;
        }
    }
}

// Validation Result Classes

/// <summary>
/// Result of configuration validation.
/// </summary>
public class ConfigurationValidationResult
{
    public bool IsValid { get; set; }
    public List<string> Errors { get; set; } = [];
    public List<string> Warnings { get; set; } = [];
    public Exception? Exception { get; set; }

    /// <summary>
    /// Gets a formatted summary of the validation result.
    /// </summary>
    public string GetSummary()
    {
        var summary = IsValid ? "✅ Configuration is valid" : "❌ Configuration validation failed";

        if (Errors.Count > 0)
        {
            summary += $"\n\nErrors ({Errors.Count}):";
            summary += string.Join("\n", Errors.Select(e => $"• {e}"));
        }

        if (Warnings.Count > 0)
        {
            summary += $"\n\nWarnings ({Warnings.Count}):";
            summary += string.Join("\n", Warnings.Select(w => $"• {w}"));
        }

        return summary;
    }
}

/// <summary>
/// Result of command-line arguments validation.
/// </summary>
public class ArgumentsValidationResult
{
    public bool IsValid { get; set; }
    public List<string> Errors { get; set; } = [];
    public List<string> Warnings { get; set; } = [];
    public Exception? Exception { get; set; }
}

/// <summary>
/// Result of file validation.
/// </summary>
public class FileValidationResult
{
    public bool IsValid { get; set; }
    public string? ErrorMessage { get; set; }
    public string? SuggestedAction { get; set; }
    public long FileSize { get; set; }
    public DateTime LastModified { get; set; }
}

/// <summary>
/// Result of directory validation.
/// </summary>
public class DirectoryValidationResult
{
    public bool IsValid { get; set; }
    public string? ErrorMessage { get; set; }
    public string? SuggestedAction { get; set; }
    public long FreeSpace { get; set; }
}

/// <summary>
/// Result of ignore file validation.
/// </summary>
public class IgnoreFileValidationResult
{
    public bool IsValid { get; set; }
    public string? ErrorMessage { get; set; }
    public string? SuggestedAction { get; set; }
    public List<string> Errors { get; set; } = [];
    public List<string> Warnings { get; set; } = [];
    public List<string> ValidPatterns { get; set; } = [];
    public int TotalPatterns { get; set; }
}

/// <summary>
/// Result of pattern validation.
/// </summary>
public class PatternValidationResult
{
    public bool IsValid { get; set; }
    public string? ErrorMessage { get; set; }
}