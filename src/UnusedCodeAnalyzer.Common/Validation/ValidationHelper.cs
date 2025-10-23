using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using UnusedCodeAnalyzer.Common.Validation.Models;

namespace UnusedCodeAnalyzer.Common.Validation
{
    /// <summary>
    /// Helper class that provides convenient validation methods and cross-platform support
    /// </summary>
    public static class ValidationHelper
    {
        private static readonly ValidationEngine _engine = new ValidationEngine(
            new ValidationOptions
            {
                EnableCascadeValidation = true,
                StopOnFirstError = false,
                MaxDepth = 15,
                MinimumSeverity = ValidationSeverity.Warning
            });

        static ValidationHelper()
        {
            RegisterAllValidators();
        }

        /// <summary>
        /// Validates a complete solution analysis with all its components
        /// </summary>
        public static ValidationResult ValidateSolutionAnalysis(SolutionAnalysis solutionAnalysis)
        {
            return _engine.Validate(solutionAnalysis, "SolutionAnalysis");
        }

        /// <summary>
        /// Validates a project analysis with all its components
        /// </summary>
        public static ValidationResult ValidateProjectAnalysis(ProjectAnalysis projectAnalysis, string contextPath = null)
        {
            return _engine.Validate(projectAnalysis, contextPath ?? "ProjectAnalysis");
        }

        /// <summary>
        /// Validates an unused symbol
        /// </summary>
        public static ValidationResult ValidateUnusedSymbol(UnusedSymbol unusedSymbol, string contextPath = null)
        {
            return _engine.Validate(unusedSymbol, contextPath ?? "UnusedSymbol");
        }

        /// <summary>
        /// Validates a source file analysis with all its components
        /// </summary>
        public static ValidationResult ValidateSourceFileAnalysis(SourceFileAnalysis sourceFileAnalysis, string contextPath = null)
        {
            return _engine.Validate(sourceFileAnalysis, contextPath ?? "SourceFileAnalysis");
        }

        /// <summary>
        /// Validates an unused file
        /// </summary>
        public static ValidationResult ValidateUnusedFile(UnusedFile unusedFile, string contextPath = null)
        {
            return _engine.Validate(unusedFile, contextPath ?? "UnusedFile");
        }

        /// <summary>
        /// Validates analysis configuration with all nested components
        /// </summary>
        public static ValidationResult ValidateAnalysisConfiguration(AnalysisConfiguration configuration, string contextPath = null)
        {
            return _engine.Validate(configuration, contextPath ?? "AnalysisConfiguration");
        }

        /// <summary>
        /// Validates analysis statistics
        /// </summary>
        public static ValidationResult ValidateAnalysisStatistics(AnalysisStatistics statistics, string contextPath = null)
        {
            return _engine.Validate(statistics, contextPath ?? "AnalysisStatistics");
        }

        /// <summary>
        /// Validates an analysis warning
        /// </summary>
        public static ValidationResult ValidateAnalysisWarning(AnalysisWarning warning, string contextPath = null)
        {
            return _engine.Validate(warning, contextPath ?? "AnalysisWarning");
        }

        /// <summary>
        /// Validates that a file path exists and is accessible (cross-platform)
        /// </summary>
        public static ValidationResult ValidateFileExists(string filePath, string[] allowedExtensions = null, string contextPath = null)
        {
            var errors = new List<ValidationError>();

            if (string.IsNullOrWhiteSpace(filePath))
            {
                errors.Add(new ValidationError(
                    "VAL176",
                    "File path cannot be null or empty.",
                    nameof(filePath),
                    filePath,
                    ValidationSeverity.Error,
                    contextPath));

                return ValidationResult.Failure(errors, contextPath);
            }

            try
            {
                var normalizedPath = NormalizePath(filePath);

                if (!File.Exists(normalizedPath))
                {
                    errors.Add(new ValidationError(
                        "VAL177",
                        $"File does not exist: {normalizedPath}",
                        nameof(filePath),
                        filePath,
                        ValidationSeverity.Error,
                        contextPath));
                }
                else
                {
                    // Check file accessibility
                    using (var stream = File.OpenRead(normalizedPath))
                    {
                        // If we can open the file for reading, it's accessible
                    }

                    // Check file extensions if specified
                    if (allowedExtensions != null && allowedExtensions.Length > 0)
                    {
                        var extension = Path.GetExtension(normalizedPath).ToLowerInvariant();
                        if (!Array.Exists(allowedExtensions, ext =>
                            string.Equals(ext, extension, StringComparison.OrdinalIgnoreCase)))
                        {
                            var allowedExtensionsStr = string.Join(", ", allowedExtensions);
                            errors.Add(new ValidationError(
                                "VAL178",
                                $"File extension '{extension}' is not allowed. Allowed extensions: {allowedExtensionsStr}",
                                nameof(filePath),
                                filePath,
                                ValidationSeverity.Error,
                                contextPath));
                        }
                    }
                }
            }
            catch (UnauthorizedAccessException ex)
            {
                errors.Add(new ValidationError(
                    "VAL179",
                    $"Access to file is denied: {ex.Message}",
                    nameof(filePath),
                    filePath,
                    ValidationSeverity.Error,
                    contextPath));
            }
            catch (Exception ex) when (ex is IOException || ex is System.Security.SecurityException)
            {
                errors.Add(new ValidationError(
                    "VAL180",
                    $"File validation error: {ex.Message}",
                    nameof(filePath),
                    filePath,
                    ValidationSeverity.Error,
                    contextPath));
            }

            return errors.Any() ? ValidationResult.Failure(errors, contextPath) : ValidationResult.Success();
        }

        /// <summary>
        /// Validates that a directory path exists and is accessible (cross-platform)
        /// </summary>
        public static ValidationResult ValidateDirectoryExists(string directoryPath, string contextPath = null)
        {
            var errors = new List<ValidationError>();

            if (string.IsNullOrWhiteSpace(directoryPath))
            {
                errors.Add(new ValidationError(
                    "VAL181",
                    "Directory path cannot be null or empty.",
                    nameof(directoryPath),
                    directoryPath,
                    ValidationSeverity.Error,
                    contextPath));

                return ValidationResult.Failure(errors, contextPath);
            }

            try
            {
                var normalizedPath = NormalizePath(directoryPath);

                if (!Directory.Exists(normalizedPath))
                {
                    errors.Add(new ValidationError(
                        "VAL182",
                        $"Directory does not exist: {normalizedPath}",
                        nameof(directoryPath),
                        directoryPath,
                        ValidationSeverity.Error,
                        contextPath));
                }
                else
                {
                    // Check directory accessibility
                    var testFile = Path.Combine(normalizedPath, ".validation_test");
                    try
                    {
                        File.WriteAllText(testFile, "test");
                        File.Delete(testFile);
                    }
                    catch (UnauthorizedAccessException)
                    {
                        errors.Add(new ValidationError(
                            "VAL183",
                            $"No write access to directory: {normalizedPath}",
                            nameof(directoryPath),
                            directoryPath,
                            ValidationSeverity.Warning,
                            contextPath));
                    }
                    catch
                    {
                        // Clean up test file if it exists
                        if (File.Exists(testFile))
                        {
                            try { File.Delete(testFile); } catch { }
                        }
                    }
                }
            }
            catch (Exception ex) when (ex is IOException || ex is System.Security.SecurityException)
            {
                errors.Add(new ValidationError(
                    "VAL184",
                    $"Directory validation error: {ex.Message}",
                    nameof(directoryPath),
                    directoryPath,
                    ValidationSeverity.Error,
                    contextPath));
            }

            return errors.Any() ? ValidationResult.Failure(errors, contextPath) : ValidationResult.Success();
        }

        /// <summary>
        /// Validates a .NET solution file (.sln)
        /// </summary>
        public static ValidationResult ValidateSolutionFile(string solutionPath, string contextPath = null)
        {
            var fileValidation = ValidateFileExists(solutionPath, new[] { ".sln" }, contextPath);
            if (!fileValidation.IsValid)
                return fileValidation;

            var errors = new List<ValidationError>();

            try
            {
                var content = File.ReadAllText(NormalizePath(solutionPath));

                // Basic solution file validation
                if (!content.Contains("Microsoft Visual Studio Solution File"))
                {
                    errors.Add(new ValidationError(
                        "VAL185",
                        "File does not appear to be a valid Visual Studio solution file.",
                        nameof(solutionPath),
                        solutionPath,
                        ValidationSeverity.Error,
                        contextPath));
                }

                // Check for project definitions
                if (!content.Contains("Project("))
                {
                    errors.Add(new ValidationError(
                        "VAL186",
                        "Solution file does not contain any project definitions.",
                        nameof(solutionPath),
                        solutionPath,
                        ValidationSeverity.Warning,
                        contextPath));
                }
            }
            catch (Exception ex)
            {
                errors.Add(new ValidationError(
                    "VAL187",
                    $"Error reading solution file: {ex.Message}",
                    nameof(solutionPath),
                    solutionPath,
                    ValidationSeverity.Error,
                    contextPath));
            }

            return errors.Any() ? ValidationResult.Failure(errors, contextPath) : ValidationResult.Success();
        }

        /// <summary>
        /// Validates a .NET project file (.csproj, .vbproj, .fsproj)
        /// </summary>
        public static ValidationResult ValidateProjectFile(string projectPath, string contextPath = null)
        {
            var allowedExtensions = new[] { ".csproj", ".vbproj", ".fsproj" };
            var fileValidation = ValidateFileExists(projectPath, allowedExtensions, contextPath);
            if (!fileValidation.IsValid)
                return fileValidation;

            var errors = new List<ValidationError>();

            try
            {
                var content = File.ReadAllText(NormalizePath(projectPath));

                // Basic project file validation
                if (!content.Contains("<Project"))
                {
                    errors.Add(new ValidationError(
                        "VAL188",
                        "File does not appear to be a valid .NET project file.",
                        nameof(projectPath),
                        projectPath,
                        ValidationSeverity.Error,
                        contextPath));
                }

                // Check for target framework
                if (!content.Contains("<TargetFramework>") && !content.Contains("<TargetFrameworks>"))
                {
                    errors.Add(new ValidationError(
                        "VAL189",
                        "Project file does not specify a target framework.",
                        nameof(projectPath),
                        projectPath,
                        ValidationSeverity.Warning,
                        contextPath));
                }
            }
            catch (Exception ex)
            {
                errors.Add(new ValidationError(
                    "VAL190",
                    $"Error reading project file: {ex.Message}",
                    nameof(projectPath),
                    projectPath,
                    ValidationSeverity.Error,
                    contextPath));
            }

            return errors.Any() ? ValidationResult.Failure(errors, contextPath) : ValidationResult.Success();
        }

        /// <summary>
        /// Normalizes a file path for the current platform (cross-platform support)
        /// </summary>
        public static string NormalizePath(string path)
        {
            if (string.IsNullOrEmpty(path))
                return path;

            try
            {
                return Path.GetFullPath(path);
            }
            catch
            {
                // If Path.GetFullPath fails, return the original path
                return path.Replace(Path.AltDirectorySeparatorChar, Path.DirectorySeparatorChar);
            }
        }

        /// <summary>
        /// Checks if a path is absolute on the current platform
        /// </summary>
        public static bool IsAbsolutePath(string path)
        {
            if (string.IsNullOrEmpty(path))
                return false;

            return Path.IsPathRooted(path);
        }

        /// <summary>
        /// Gets platform-specific path information
        /// </summary>
        public static PlatformPathInfo GetPlatformPathInfo()
        {
            return new PlatformPathInfo
            {
                IsWindows = RuntimeInformation.IsOSPlatform(OSPlatform.Windows),
                IsLinux = RuntimeInformation.IsOSPlatform(OSPlatform.Linux),
                IsMacOS = RuntimeInformation.IsOSPlatform(OSPlatform.OSX),
                DirectorySeparatorChar = Path.DirectorySeparatorChar,
                AltDirectorySeparatorChar = Path.AltDirectorySeparatorChar,
                PathSeparator = Path.PathSeparator,
                InvalidPathChars = Path.GetInvalidPathChars()
            };
        }

        private static void RegisterAllValidators()
        {
            _engine.RegisterValidator<SolutionAnalysis>(new SolutionAnalysisValidator());
            _engine.RegisterValidator<ProjectAnalysis>(new ProjectAnalysisValidator());
            _engine.RegisterValidator<UnusedSymbol>(new UnusedSymbolValidator());
            _engine.RegisterValidator<SourceFileAnalysis>(new SourceFileAnalysisValidator());
            _engine.RegisterValidator<UnusedFile>(new UnusedFileValidator());
            _engine.RegisterValidator<AnalysisConfiguration>(new AnalysisConfigurationValidator());
            _engine.RegisterValidator<AnalysisStatistics>(new AnalysisStatisticsValidator());
            _engine.RegisterValidator<AnalysisWarning>(new AnalysisWarningValidator());
            _engine.RegisterValidator<IgnoreConfiguration>(new AnalysisConfigurationValidator.IgnoreConfigurationValidator());
        }
    }

    /// <summary>
    /// Platform-specific path information
    /// </summary>
    public class PlatformPathInfo
    {
        public bool IsWindows { get; set; }
        public bool IsLinux { get; set; }
        public bool IsMacOS { get; set; }
        public char DirectorySeparatorChar { get; set; }
        public char AltDirectorySeparatorChar { get; set; }
        public char PathSeparator { get; set; }
        public char[] InvalidPathChars { get; set; }

        public string GetPlatformName()
        {
            if (IsWindows) return "Windows";
            if (IsLinux) return "Linux";
            if (IsMacOS) return "macOS";
            return "Unknown";
        }
    }
}