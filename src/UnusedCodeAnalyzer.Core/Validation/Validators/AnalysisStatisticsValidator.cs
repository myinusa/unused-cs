using System;
using System.Collections.Generic;
using System.Linq;
using UnusedCodeAnalyzer.Common.Validation;
using UnusedCodeAnalyzer.Core.Models.Analysis;

using UnusedCodeAnalyzer.Core.Models.Enums;
namespace UnusedCodeAnalyzer.Core.Validation.Validators
{
    /// <summary>
    /// Validator for AnalysisStatistics objects
    /// </summary>
    public class AnalysisStatisticsValidator : IValidator<AnalysisStatistics>
    {
        public ValidationResult Validate(AnalysisStatistics instance, ValidationContext context)
        {
            var errors = new List<ValidationError>();

            // Validate count fields
            errors.AddRange(ValidateCounts(instance, context));

            // Validate time-related fields
            errors.AddRange(ValidateTiming(instance, context));

            // Validate project analysis times
            errors.AddRange(ValidateProjectAnalysisTimes(instance, context));

            // Validate business rules
            errors.AddRange(ValidateBusinessRules(instance, context));

            return errors.Any() ? ValidationResult.Failure(errors, context.ContextPath) : ValidationResult.Success();
        }

        ValidationResult IValidator.Validate(object instance, ValidationContext context)
        {
            if (instance is not AnalysisStatistics analysisStatistics)
            {
                var error = new ValidationError(
                    "VAL132",
                    "Expected AnalysisStatistics instance.",
                    context.MemberName,
                    instance,
                    ValidationSeverity.Error,
                    context.ContextPath);

                return ValidationResult.Failure(error);
            }

            return Validate(analysisStatistics, context);
        }

        private IEnumerable<ValidationError> ValidateCounts(AnalysisStatistics instance, ValidationContext context)
        {
            var errors = new List<ValidationError>();

            // Validate non-negative counts
            if (instance.TotalProjects < 0)
            {
                errors.Add(new ValidationError(
                    "VAL133",
                    "TotalProjects cannot be negative.",
                    nameof(instance.TotalProjects),
                    instance.TotalProjects,
                    ValidationSeverity.Error,
                    context.ContextPath));
            }

            if (instance.TotalFiles < 0)
            {
                errors.Add(new ValidationError(
                    "VAL134",
                    "TotalFiles cannot be negative.",
                    nameof(instance.TotalFiles),
                    instance.TotalFiles,
                    ValidationSeverity.Error,
                    context.ContextPath));
            }

            if (instance.TotalSymbols < 0)
            {
                errors.Add(new ValidationError(
                    "VAL135",
                    "TotalSymbols cannot be negative.",
                    nameof(instance.TotalSymbols),
                    instance.TotalSymbols,
                    ValidationSeverity.Error,
                    context.ContextPath));
            }

            if (instance.UnusedFiles < 0)
            {
                errors.Add(new ValidationError(
                    "VAL136",
                    "UnusedFiles cannot be negative.",
                    nameof(instance.UnusedFiles),
                    instance.UnusedFiles,
                    ValidationSeverity.Error,
                    context.ContextPath));
            }

            if (instance.UnusedSymbols < 0)
            {
                errors.Add(new ValidationError(
                    "VAL137",
                    "UnusedSymbols cannot be negative.",
                    nameof(instance.UnusedSymbols),
                    instance.UnusedSymbols,
                    ValidationSeverity.Error,
                    context.ContextPath));
            }

            if (instance.ExcludedFiles < 0)
            {
                errors.Add(new ValidationError(
                    "VAL138",
                    "ExcludedFiles cannot be negative.",
                    nameof(instance.ExcludedFiles),
                    instance.ExcludedFiles,
                    ValidationSeverity.Error,
                    context.ContextPath));
            }

            if (instance.ExcludedSymbols < 0)
            {
                errors.Add(new ValidationError(
                    "VAL139",
                    "ExcludedSymbols cannot be negative.",
                    nameof(instance.ExcludedSymbols),
                    instance.ExcludedSymbols,
                    ValidationSeverity.Error,
                    context.ContextPath));
            }

            // Validate logical relationships
            if (instance.UnusedFiles > instance.TotalFiles)
            {
                errors.Add(new ValidationError(
                    "VAL140",
                    $"UnusedFiles ({instance.UnusedFiles}) cannot be greater than TotalFiles ({instance.TotalFiles}).",
                    nameof(instance.UnusedFiles),
                    instance.UnusedFiles,
                    ValidationSeverity.Error,
                    context.ContextPath));
            }

            if (instance.UnusedSymbols > instance.TotalSymbols)
            {
                errors.Add(new ValidationError(
                    "VAL141",
                    $"UnusedSymbols ({instance.UnusedSymbols}) cannot be greater than TotalSymbols ({instance.TotalSymbols}).",
                    nameof(instance.UnusedSymbols),
                    instance.UnusedSymbols,
                    ValidationSeverity.Error,
                    context.ContextPath));
            }

            if (instance.ExcludedFiles > instance.TotalFiles)
            {
                errors.Add(new ValidationError(
                    "VAL142",
                    $"ExcludedFiles ({instance.ExcludedFiles}) cannot be greater than TotalFiles ({instance.TotalFiles}).",
                    nameof(instance.ExcludedFiles),
                    instance.ExcludedFiles,
                    ValidationSeverity.Error,
                    context.ContextPath));
            }

            if (instance.ExcludedSymbols > instance.TotalSymbols)
            {
                errors.Add(new ValidationError(
                    "VAL143",
                    $"ExcludedSymbols ({instance.ExcludedSymbols}) cannot be greater than TotalSymbols ({instance.TotalSymbols}).",
                    nameof(instance.ExcludedSymbols),
                    instance.ExcludedSymbols,
                    ValidationSeverity.Error,
                    context.ContextPath));
            }

            // Validate that counts don't overlap incorrectly
            var totalProcessedFiles = instance.UnusedFiles + instance.ExcludedFiles;
            if (totalProcessedFiles > instance.TotalFiles)
            {
                errors.Add(new ValidationError(
                    "VAL144",
                    $"Sum of UnusedFiles ({instance.UnusedFiles}) and ExcludedFiles ({instance.ExcludedFiles}) cannot exceed TotalFiles ({instance.TotalFiles}).",
                    nameof(instance.TotalFiles),
                    instance.TotalFiles,
                    ValidationSeverity.Warning,
                    context.ContextPath));
            }

            var totalProcessedSymbols = instance.UnusedSymbols + instance.ExcludedSymbols;
            if (totalProcessedSymbols > instance.TotalSymbols)
            {
                errors.Add(new ValidationError(
                    "VAL145",
                    $"Sum of UnusedSymbols ({instance.UnusedSymbols}) and ExcludedSymbols ({instance.ExcludedSymbols}) cannot exceed TotalSymbols ({instance.TotalSymbols}).",
                    nameof(instance.TotalSymbols),
                    instance.TotalSymbols,
                    ValidationSeverity.Warning,
                    context.ContextPath));
            }

            return errors;
        }

        private IEnumerable<ValidationError> ValidateTiming(AnalysisStatistics instance, ValidationContext context)
        {
            var errors = new List<ValidationError>();

            if (instance.TotalAnalysisTime < TimeSpan.Zero)
            {
                errors.Add(new ValidationError(
                    "VAL146",
                    "TotalAnalysisTime cannot be negative.",
                    nameof(instance.TotalAnalysisTime),
                    instance.TotalAnalysisTime,
                    ValidationSeverity.Error,
                    context.ContextPath));
            }

            // Validate reasonable time limits
            if (instance.TotalAnalysisTime > TimeSpan.FromDays(1))
            {
                errors.Add(new ValidationError(
                    "VAL147",
                    "TotalAnalysisTime exceeds reasonable limit (24 hours).",
                    nameof(instance.TotalAnalysisTime),
                    instance.TotalAnalysisTime,
                    ValidationSeverity.Warning,
                    context.ContextPath));
            }

            if (instance.TotalAnalysisTime == TimeSpan.Zero && instance.TotalProjects > 0)
            {
                errors.Add(new ValidationError(
                    "VAL148",
                    "TotalAnalysisTime is zero but TotalProjects is greater than zero.",
                    nameof(instance.TotalAnalysisTime),
                    instance.TotalAnalysisTime,
                    ValidationSeverity.Warning,
                    context.ContextPath));
            }

            return errors;
        }

        private IEnumerable<ValidationError> ValidateProjectAnalysisTimes(AnalysisStatistics instance, ValidationContext context)
        {
            var errors = new List<ValidationError>();

            if (instance.ProjectAnalysisTimes == null)
            {
                errors.Add(new ValidationError(
                    "VAL149",
                    "ProjectAnalysisTimes dictionary cannot be null.",
                    nameof(instance.ProjectAnalysisTimes),
                    null,
                    ValidationSeverity.Error,
                    context.ContextPath));
            }
            else
            {
                // Validate that all project analysis times are non-negative
                foreach (var kvp in instance.ProjectAnalysisTimes)
                {
                    if (string.IsNullOrWhiteSpace(kvp.Key))
                    {
                        errors.Add(new ValidationError(
                            "VAL150",
                            "ProjectAnalysisTimes cannot have null or empty project names.",
                            nameof(instance.ProjectAnalysisTimes),
                            kvp.Key,
                            ValidationSeverity.Error,
                            context.ContextPath));
                    }

                    if (kvp.Value < TimeSpan.Zero)
                    {
                        errors.Add(new ValidationError(
                            "VAL151",
                            $"Project analysis time cannot be negative for project '{kvp.Key}'.",
                            nameof(instance.ProjectAnalysisTimes),
                            kvp.Value,
                            ValidationSeverity.Error,
                            context.ContextPath));
                    }

                    if (kvp.Value > TimeSpan.FromHours(12))
                    {
                        errors.Add(new ValidationError(
                            "VAL152",
                            $"Project analysis time exceeds reasonable limit (12 hours) for project '{kvp.Key}'.",
                            nameof(instance.ProjectAnalysisTimes),
                            kvp.Value,
                            ValidationSeverity.Warning,
                            context.ContextPath));
                    }
                }

                // Validate that project analysis times sum up correctly
                var sumOfProjectTimes = TimeSpan.FromMilliseconds(instance.ProjectAnalysisTimes.Values.Sum(t => t.TotalMilliseconds));
                var totalAnalysisTime = instance.TotalAnalysisTime;

                if (Math.Abs((sumOfProjectTimes - totalAnalysisTime).TotalMilliseconds) > 100) // Allow 100ms tolerance
                {
                    errors.Add(new ValidationError(
                        "VAL153",
                        $"Sum of project analysis times ({sumOfProjectTimes}) does not match TotalAnalysisTime ({totalAnalysisTime}).",
                        nameof(instance.TotalAnalysisTime),
                        totalAnalysisTime,
                        ValidationSeverity.Warning,
                        context.ContextPath));
                }

                // Validate that we have analysis times for all projects
                if (instance.TotalProjects > 0 && instance.ProjectAnalysisTimes.Count != instance.TotalProjects)
                {
                    errors.Add(new ValidationError(
                        "VAL154",
                        $"ProjectAnalysisTimes count ({instance.ProjectAnalysisTimes.Count}) does not match TotalProjects ({instance.TotalProjects}).",
                        nameof(instance.ProjectAnalysisTimes),
                        instance.ProjectAnalysisTimes.Count,
                        ValidationSeverity.Warning,
                        context.ContextPath));
                }
            }

            return errors;
        }

        private IEnumerable<ValidationError> ValidateBusinessRules(AnalysisStatistics instance, ValidationContext context)
        {
            var errors = new List<ValidationError>();

            // Validate performance consistency
            if (instance.Performance != null)
            {
                // Check if performance metrics make sense with timing data
                if (instance.TotalAnalysisTime > TimeSpan.Zero && instance.TotalProjects > 0)
                {
                    var avgTimePerProject = instance.TotalAnalysisTime.TotalMilliseconds / instance.TotalProjects;
                    if (avgTimePerProject < 1) // Less than 1ms per project seems unrealistic
                    {
                        errors.Add(new ValidationError(
                            "VAL155",
                            $"Average analysis time per project seems too low: {avgTimePerProject:F2}ms.",
                            nameof(instance.TotalAnalysisTime),
                            instance.TotalAnalysisTime,
                            ValidationSeverity.Info,
                            context.ContextPath));
                    }
                }
            }

            // Validate analysis completeness
            if (instance.TotalProjects == 0)
            {
                if (instance.TotalFiles > 0 || instance.TotalSymbols > 0)
                {
                    errors.Add(new ValidationError(
                        "VAL156",
                        "TotalProjects is zero but TotalFiles or TotalSymbols is greater than zero.",
                        nameof(instance.TotalProjects),
                        instance.TotalProjects,
                        ValidationSeverity.Warning,
                        context.ContextPath));
                }
            }

            // Validate reasonable ratios
            if (instance.TotalFiles > 0 && instance.TotalSymbols > 0)
            {
                var avgSymbolsPerFile = (double)instance.TotalSymbols / instance.TotalFiles;
                if (avgSymbolsPerFile > 10000) // More than 10k symbols per file seems excessive
                {
                    errors.Add(new ValidationError(
                        "VAL157",
                        $"Average symbols per file seems high: {avgSymbolsPerFile:F1}.",
                        nameof(instance.TotalSymbols),
                        instance.TotalSymbols,
                        ValidationSeverity.Info,
                        context.ContextPath));
                }
            }

            return errors;
        }
    }
}