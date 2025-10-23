using System;
using System.Collections.Generic;
using System.IO;
using UnusedCodeAnalyzer.Common.Validation;
using UnusedCodeAnalyzer.Core.Models.Analysis;
using System.Linq;
using UnusedCodeAnalyzer.Core.Models.Enums;

namespace UnusedCodeAnalyzer.Core.Validation.Validators
{
    /// <summary>
    /// Validator for ProjectAnalysis objects
    /// </summary>
    public class ProjectAnalysisValidator : IValidator<ProjectAnalysis>
    {
        public ValidationResult Validate(ProjectAnalysis instance, ValidationContext context)
        {
            var errors = new List<ValidationError>();

            // Validate ProjectPath
            errors.AddRange(ValidateProjectPath(instance, context));

            // Validate ProjectName
            errors.AddRange(ValidateProjectName(instance, context));

            // Validate TargetFramework
            errors.AddRange(ValidateTargetFramework(instance, context));

            // Validate SourceFiles
            errors.AddRange(ValidateSourceFiles(instance, context));

            // Validate UnusedSymbols and UnusedFiles
            errors.AddRange(ValidateUnusedItems(instance, context));

            // Validate Statistics
            errors.AddRange(ValidateStatistics(instance, context));

            // Validate collections
            errors.AddRange(ValidateCollections(instance, context));

            // Validate business rules
            errors.AddRange(ValidateBusinessRules(instance, context));

            return errors.Any() ? ValidationResult.Failure(errors, context.ContextPath) : ValidationResult.Success();
        }

        ValidationResult IValidator.Validate(object instance, ValidationContext context)
        {
            if (instance is not ProjectAnalysis projectAnalysis)
            {
                var error = new ValidationError(
                    "VAL024",
                    "Expected ProjectAnalysis instance.",
                    context.MemberName,
                    instance,
                    ValidationSeverity.Error,
                    context.ContextPath);

                return ValidationResult.Failure(error);
            }

            return Validate(projectAnalysis, context);
        }

        private IEnumerable<ValidationError> ValidateProjectPath(ProjectAnalysis instance, ValidationContext context)
        {
            var errors = new List<ValidationError>();

            if (string.IsNullOrEmpty(instance.ProjectPath))
            {
                errors.Add(new ValidationError(
                    "VAL025",
                    "ProjectPath is required.",
                    nameof(instance.ProjectPath),
                    instance.ProjectPath,
                    ValidationSeverity.Error,
                    context.ContextPath));
            }
            else
            {
                try
                {
                    var fullPath = Path.GetFullPath(instance.ProjectPath);

                    if (!File.Exists(fullPath))
                    {
                        errors.Add(new ValidationError(
                            "VAL026",
                            $"Project file does not exist: {fullPath}",
                            nameof(instance.ProjectPath),
                            instance.ProjectPath,
                            ValidationSeverity.Error,
                            context.ContextPath));
                    }
                    else if (!Path.GetExtension(fullPath).Equals(".csproj", StringComparison.OrdinalIgnoreCase) &&
                             !Path.GetExtension(fullPath).Equals(".vbproj", StringComparison.OrdinalIgnoreCase) &&
                             !Path.GetExtension(fullPath).Equals(".fsproj", StringComparison.OrdinalIgnoreCase))
                    {
                        errors.Add(new ValidationError(
                            "VAL027",
                            $"Project file must have a valid project extension (.csproj, .vbproj, .fsproj): {fullPath}",
                            nameof(instance.ProjectPath),
                            instance.ProjectPath,
                            ValidationSeverity.Error,
                            context.ContextPath));
                    }
                }
                catch (Exception ex)
                {
                    errors.Add(new ValidationError(
                        "VAL028",
                        $"Invalid ProjectPath format: {ex.Message}",
                        nameof(instance.ProjectPath),
                        instance.ProjectPath,
                        ValidationSeverity.Error,
                        context.ContextPath));
                }
            }

            return errors;
        }

        private IEnumerable<ValidationError> ValidateProjectName(ProjectAnalysis instance, ValidationContext context)
        {
            var errors = new List<ValidationError>();

            if (string.IsNullOrWhiteSpace(instance.ProjectName))
            {
                errors.Add(new ValidationError(
                    "VAL029",
                    "ProjectName is required.",
                    nameof(instance.ProjectName),
                    instance.ProjectName,
                    ValidationSeverity.Error,
                    context.ContextPath));
            }

            return errors;
        }

        private IEnumerable<ValidationError> ValidateTargetFramework(ProjectAnalysis instance, ValidationContext context)
        {
            var errors = new List<ValidationError>();

            if (string.IsNullOrWhiteSpace(instance.TargetFramework))
            {
                errors.Add(new ValidationError(
                    "VAL030",
                    "TargetFramework is required.",
                    nameof(instance.TargetFramework),
                    instance.TargetFramework,
                    ValidationSeverity.Error,
                    context.ContextPath));
            }
            else
            {
                // Basic validation for target framework format
                var validFrameworks = new[]
                {
                    "net", "netcoreapp", "netstandard", "netframework",
                    "net5", "net6", "net7", "net8", "net9"
                };

                var frameworkLower = instance.TargetFramework.ToLowerInvariant();
                if (!validFrameworks.Any(framework => frameworkLower.StartsWith(framework)))
                {
                    errors.Add(new ValidationError(
                        "VAL031",
                        $"Invalid TargetFramework format: {instance.TargetFramework}",
                        nameof(instance.TargetFramework),
                        instance.TargetFramework,
                        ValidationSeverity.Warning,
                        context.ContextPath));
                }
            }

            return errors;
        }

        private IEnumerable<ValidationError> ValidateSourceFiles(ProjectAnalysis instance, ValidationContext context)
        {
            var errors = new List<ValidationError>();

            if (instance.SourceFiles == null)
            {
                errors.Add(new ValidationError(
                    "VAL032",
                    "SourceFiles collection cannot be null.",
                    nameof(instance.SourceFiles),
                    null,
                    ValidationSeverity.Error,
                    context.ContextPath));
            }
            else
            {
                // Check for duplicate file paths
                var duplicatePaths = instance.SourceFiles
                    .Where(sf => !string.IsNullOrEmpty(sf.FilePath))
                    .GroupBy(sf => sf.FilePath.ToLowerInvariant())
                    .Where(g => g.Count() > 1)
                    .Select(g => g.Key);

                foreach (var duplicate in duplicatePaths)
                {
                    errors.Add(new ValidationError(
                        "VAL033",
                        $"Duplicate source file found: {duplicate}",
                        nameof(instance.SourceFiles),
                        duplicate,
                        ValidationSeverity.Warning,
                        context.ContextPath));
                }
            }

            return errors;
        }

        private IEnumerable<ValidationError> ValidateUnusedItems(ProjectAnalysis instance, ValidationContext context)
        {
            var errors = new List<ValidationError>();

            if (instance.UnusedSymbols == null)
            {
                errors.Add(new ValidationError(
                    "VAL034",
                    "UnusedSymbols collection cannot be null.",
                    nameof(instance.UnusedSymbols),
                    null,
                    ValidationSeverity.Error,
                    context.ContextPath));
            }

            if (instance.UnusedFiles == null)
            {
                errors.Add(new ValidationError(
                    "VAL035",
                    "UnusedFiles collection cannot be null.",
                    nameof(instance.UnusedFiles),
                    null,
                    ValidationSeverity.Error,
                    context.ContextPath));
            }

            return errors;
        }

        private IEnumerable<ValidationError> ValidateStatistics(ProjectAnalysis instance, ValidationContext context)
        {
            var errors = new List<ValidationError>();

            if (instance.Statistics == null)
            {
                errors.Add(new ValidationError(
                    "VAL036",
                    "Statistics is required.",
                    nameof(instance.Statistics),
                    null,
                    ValidationSeverity.Error,
                    context.ContextPath));
            }

            return errors;
        }

        private IEnumerable<ValidationError> ValidateCollections(ProjectAnalysis instance, ValidationContext context)
        {
            var errors = new List<ValidationError>();

            if (instance.ProjectReferences != null)
            {
                var invalidReferences = instance.ProjectReferences
                    .Where(pr => string.IsNullOrWhiteSpace(pr))
                    .ToList();

                foreach (var invalidRef in invalidReferences)
                {
                    errors.Add(new ValidationError(
                        "VAL037",
                        "ProjectReferences cannot contain null or empty strings.",
                        nameof(instance.ProjectReferences),
                        invalidRef,
                        ValidationSeverity.Warning,
                        context.ContextPath));
                }
            }

            if (instance.PackageReferences != null)
            {
                var invalidPackages = instance.PackageReferences
                    .Where(pr => string.IsNullOrWhiteSpace(pr))
                    .ToList();

                foreach (var invalidPkg in invalidPackages)
                {
                    errors.Add(new ValidationError(
                        "VAL038",
                        "PackageReferences cannot contain null or empty strings.",
                        nameof(instance.PackageReferences),
                        invalidPkg,
                        ValidationSeverity.Warning,
                        context.ContextPath));
                }
            }

            return errors;
        }

        private IEnumerable<ValidationError> ValidateBusinessRules(ProjectAnalysis instance, ValidationContext context)
        {
            var errors = new List<ValidationError>();

            // Check if project with C# files has SourceFiles analyzed
            if (instance.SourceFiles != null && !instance.SourceFiles.Any() &&
                !string.IsNullOrEmpty(instance.ProjectPath))
            {
                try
                {
                    var projectDir = Path.GetDirectoryName(Path.GetFullPath(instance.ProjectPath));
                    if (projectDir != null && Directory.Exists(projectDir))
                    {
                        var csFiles = Directory.GetFiles(projectDir, "*.cs", SearchOption.AllDirectories);
                        if (csFiles.Length > 0)
                        {
                            errors.Add(new ValidationError(
                                "VAL039",
                                $"Project '{instance.ProjectName}' contains C# files but no SourceFiles were analyzed.",
                                nameof(instance.SourceFiles),
                                instance.SourceFiles.Count,
                                ValidationSeverity.Warning,
                                context.ContextPath));
                        }
                    }
                }
                catch
                {
                    // Ignore file system errors for business rules
                }
            }

            // Validate relationship between counts
            if (instance.Statistics != null && instance.UnusedSymbols != null && instance.SourceFiles != null)
            {
                var totalUnusedSymbols = instance.UnusedSymbols.Count;
                var totalSourceFiles = instance.SourceFiles.Count;
                var filesWithUnusedSymbols = instance.SourceFiles.Count(sf => sf.UnusedSymbolsList?.Any() == true);

                if (totalUnusedSymbols > 0 && filesWithUnusedSymbols == 0)
                {
                    errors.Add(new ValidationError(
                        "VAL040",
                        "Project has unused symbols but no source files with unused symbols detected.",
                        nameof(instance.UnusedSymbols),
                        totalUnusedSymbols,
                        ValidationSeverity.Warning,
                        context.ContextPath));
                }
            }

            return errors;
        }
    }
}