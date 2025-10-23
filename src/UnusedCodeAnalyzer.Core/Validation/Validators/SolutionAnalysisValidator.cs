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
    /// Validator for SolutionAnalysis objects
    /// </summary>
    public class SolutionAnalysisValidator : IValidator<SolutionAnalysis>
    {
        public ValidationResult Validate(SolutionAnalysis instance, ValidationContext context)
        {
            var errors = new List<ValidationError>();

            // Validate SolutionPath
            errors.AddRange(ValidateSolutionPath(instance, context));

            // Validate SolutionName
            errors.AddRange(ValidateSolutionName(instance, context));

            // Validate Projects collection
            errors.AddRange(ValidateProjects(instance, context));

            // Validate Configuration
            errors.AddRange(ValidateConfiguration(instance, context));

            // Validate Statistics
            errors.AddRange(ValidateStatistics(instance, context));

            // Validate AnalysisTime and AnalysisDuration
            errors.AddRange(ValidateAnalysisTiming(instance, context));

            // Validate business rules
            errors.AddRange(ValidateBusinessRules(instance, context));

            return errors.Any() ? ValidationResult.Failure(errors, context.ContextPath) : ValidationResult.Success();
        }

        ValidationResult IValidator.Validate(object instance, ValidationContext context)
        {
            if (instance is not SolutionAnalysis solutionAnalysis)
            {
                var error = new ValidationError(
                    "VAL008",
                    "Expected SolutionAnalysis instance.",
                    context.MemberName,
                    instance,
                    ValidationSeverity.Error,
                    context.ContextPath);

                return ValidationResult.Failure(error);
            }

            return Validate(solutionAnalysis, context);
        }

        private IEnumerable<ValidationError> ValidateSolutionPath(SolutionAnalysis instance, ValidationContext context)
        {
            var errors = new List<ValidationError>();

            if (string.IsNullOrEmpty(instance.SolutionPath))
            {
                errors.Add(new ValidationError(
                    "VAL009",
                    "SolutionPath is required.",
                    nameof(instance.SolutionPath),
                    instance.SolutionPath,
                    ValidationSeverity.Error,
                    context.ContextPath));
            }
            else
            {
                try
                {
                    var fullPath = Path.GetFullPath(instance.SolutionPath);

                    if (!File.Exists(fullPath))
                    {
                        errors.Add(new ValidationError(
                            "VAL010",
                            $"Solution file does not exist: {fullPath}",
                            nameof(instance.SolutionPath),
                            instance.SolutionPath,
                            ValidationSeverity.Error,
                            context.ContextPath));
                    }
                    else if (!Path.GetExtension(fullPath).Equals(".sln", StringComparison.OrdinalIgnoreCase))
                    {
                        errors.Add(new ValidationError(
                            "VAL011",
                            $"Solution file must have .sln extension: {fullPath}",
                            nameof(instance.SolutionPath),
                            instance.SolutionPath,
                            ValidationSeverity.Error,
                            context.ContextPath));
                    }
                }
                catch (Exception ex)
                {
                    errors.Add(new ValidationError(
                        "VAL012",
                        $"Invalid SolutionPath format: {ex.Message}",
                        nameof(instance.SolutionPath),
                        instance.SolutionPath,
                        ValidationSeverity.Error,
                        context.ContextPath));
                }
            }

            return errors;
        }

        private IEnumerable<ValidationError> ValidateSolutionName(SolutionAnalysis instance, ValidationContext context)
        {
            var errors = new List<ValidationError>();

            if (string.IsNullOrWhiteSpace(instance.SolutionName))
            {
                errors.Add(new ValidationError(
                    "VAL013",
                    "SolutionName is required.",
                    nameof(instance.SolutionName),
                    instance.SolutionName,
                    ValidationSeverity.Error,
                    context.ContextPath));
            }

            return errors;
        }

        private IEnumerable<ValidationError> ValidateProjects(SolutionAnalysis instance, ValidationContext context)
        {
            var errors = new List<ValidationError>();

            if (instance.Projects == null)
            {
                errors.Add(new ValidationError(
                    "VAL014",
                    "Projects collection cannot be null.",
                    nameof(instance.Projects),
                    null,
                    ValidationSeverity.Error,
                    context.ContextPath));
            }
            else if (!instance.Projects.Any())
            {
                errors.Add(new ValidationError(
                    "VAL015",
                    "Projects collection cannot be empty.",
                    nameof(instance.Projects),
                    instance.Projects.Count,
                    ValidationSeverity.Warning,
                    context.ContextPath));
            }
            else
            {
                // Check for duplicate project names
                var duplicateProjects = instance.Projects
                    .GroupBy(p => p.ProjectName)
                    .Where(g => g.Count() > 1)
                    .Select(g => g.Key);

                foreach (var duplicate in duplicateProjects)
                {
                    errors.Add(new ValidationError(
                        "VAL016",
                        $"Duplicate project name found: {duplicate}",
                        nameof(instance.Projects),
                        duplicate,
                        ValidationSeverity.Warning,
                        context.ContextPath));
                }

                // Check for duplicate project paths
                var duplicatePaths = instance.Projects
                    .Select(p => p.ProjectPath?.ToLowerInvariant())
                    .Where(path => !string.IsNullOrEmpty(path))
                    .GroupBy(path => path)
                    .Where(g => g.Count() > 1)
                    .Select(g => g.Key);

                foreach (var duplicate in duplicatePaths)
                {
                    errors.Add(new ValidationError(
                        "VAL017",
                        $"Duplicate project path found: {duplicate}",
                        nameof(instance.Projects),
                        duplicate,
                        ValidationSeverity.Warning,
                        context.ContextPath));
                }
            }

            return errors;
        }

        private IEnumerable<ValidationError> ValidateConfiguration(SolutionAnalysis instance, ValidationContext context)
        {
            var errors = new List<ValidationError>();

            if (instance.Configuration == null)
            {
                errors.Add(new ValidationError(
                    "VAL018",
                    "Configuration is required.",
                    nameof(instance.Configuration),
                    null,
                    ValidationSeverity.Error,
                    context.ContextPath));
            }

            return errors;
        }

        private IEnumerable<ValidationError> ValidateStatistics(SolutionAnalysis instance, ValidationContext context)
        {
            var errors = new List<ValidationError>();

            if (instance.Statistics == null)
            {
                errors.Add(new ValidationError(
                    "VAL019",
                    "Statistics is required.",
                    nameof(instance.Statistics),
                    null,
                    ValidationSeverity.Error,
                    context.ContextPath));
            }

            return errors;
        }

        private IEnumerable<ValidationError> ValidateAnalysisTiming(SolutionAnalysis instance, ValidationContext context)
        {
            var errors = new List<ValidationError>();

            if (instance.AnalysisTime == default)
            {
                errors.Add(new ValidationError(
                    "VAL020",
                    "AnalysisTime must be set.",
                    nameof(instance.AnalysisTime),
                    instance.AnalysisTime,
                    ValidationSeverity.Warning,
                    context.ContextPath));
            }

            if (instance.AnalysisDuration < TimeSpan.Zero)
            {
                errors.Add(new ValidationError(
                    "VAL021",
                    "AnalysisDuration cannot be negative.",
                    nameof(instance.AnalysisDuration),
                    instance.AnalysisDuration,
                    ValidationSeverity.Error,
                    context.ContextPath));
            }

            if (instance.AnalysisDuration > TimeSpan.FromHours(24))
            {
                errors.Add(new ValidationError(
                    "VAL022",
                    "AnalysisDuration exceeds reasonable limit (24 hours).",
                    nameof(instance.AnalysisDuration),
                    instance.AnalysisDuration,
                    ValidationSeverity.Warning,
                    context.ContextPath));
            }

            return errors;
        }

        private IEnumerable<ValidationError> ValidateBusinessRules(SolutionAnalysis instance, ValidationContext context)
        {
            var errors = new List<ValidationError>();

            // Validate that all projects belong to this solution
            if (instance.Projects != null && !string.IsNullOrEmpty(instance.SolutionPath))
            {
                try
                {
                    var solutionDir = Path.GetDirectoryName(Path.GetFullPath(instance.SolutionPath));

                    foreach (var project in instance.Projects)
                    {
                        if (!string.IsNullOrEmpty(project.ProjectPath))
                        {
                            var projectFullPath = Path.GetFullPath(project.ProjectPath);
                            var projectDir = Path.GetDirectoryName(projectFullPath);

                            // Check if project is in a reasonable location relative to solution
                            if (!projectDir.StartsWith(solutionDir, StringComparison.OrdinalIgnoreCase) &&
                                !IsNuGetCachePath(projectDir))
                            {
                                errors.Add(new ValidationError(
                                    "VAL023",
                                    $"Project '{project.ProjectName}' is located outside the solution directory: {projectFullPath}",
                                    nameof(instance.Projects),
                                    project.ProjectPath,
                                    ValidationSeverity.Warning,
                                    context.ContextPath));
                            }
                        }
                    }
                }
                catch
                {
                    // Ignore path validation errors for business rules
                }
            }

            return errors;
        }

        private static bool IsNuGetCachePath(string path)
        {
            return path.Contains(".nuget") || path.Contains("packages") || path.Contains("NuGetFallbackFolder");
        }
    }
}