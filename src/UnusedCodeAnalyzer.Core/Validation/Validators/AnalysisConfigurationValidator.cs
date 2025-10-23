using System;
using System.Collections.Generic;
using System.Linq;
using UnusedCodeAnalyzer.Common.Validation;
using UnusedCodeAnalyzer.Core.Models.Configuration;
using UnusedCodeAnalyzer.Core.Models.Analysis;
using UnusedCodeAnalyzer.Core.Models.Enums;

namespace UnusedCodeAnalyzer.Core.Validation.Validators
{
    /// <summary>
    /// Validator for AnalysisConfiguration objects
    /// </summary>
    public class AnalysisConfigurationValidator : IValidator<AnalysisConfiguration>
    {
        public ValidationResult Validate(AnalysisConfiguration instance, ValidationContext context)
        {
            var errors = new List<ValidationError>();

            // Validate nested configurations
            errors.AddRange(ValidateNestedConfigurations(instance, context));

            // Validate configuration consistency
            errors.AddRange(ValidateConfigurationConsistency(instance, context));

            return errors.Any() ? ValidationResult.Failure(errors, context.ContextPath) : ValidationResult.Success();
        }

        ValidationResult IValidator.Validate(object instance, ValidationContext context)
        {
            if (instance is not AnalysisConfiguration analysisConfiguration)
            {
                var error = new ValidationError(
                    "VAL113",
                    "Expected AnalysisConfiguration instance.",
                    context.MemberName,
                    instance,
                    ValidationSeverity.Error,
                    context.ContextPath);

                return ValidationResult.Failure(error);
            }

            return Validate(analysisConfiguration, context);
        }

        private IEnumerable<ValidationError> ValidateNestedConfigurations(AnalysisConfiguration instance, ValidationContext context)
        {
            var errors = new List<ValidationError>();

            if (instance.IgnoreRules == null)
            {
                errors.Add(new ValidationError(
                    "VAL114",
                    "IgnoreRules configuration is required.",
                    nameof(instance.IgnoreRules),
                    null,
                    ValidationSeverity.Error,
                    context.ContextPath));
            }

            if (instance.Options == null)
            {
                errors.Add(new ValidationError(
                    "VAL115",
                    "Options configuration is required.",
                    nameof(instance.Options),
                    null,
                    ValidationSeverity.Error,
                    context.ContextPath));
            }

            if (instance.Output == null)
            {
                errors.Add(new ValidationError(
                    "VAL116",
                    "Output configuration is required.",
                    nameof(instance.Output),
                    null,
                    ValidationSeverity.Error,
                    context.ContextPath));
            }

            if (instance.Performance == null)
            {
                errors.Add(new ValidationError(
                    "VAL117",
                    "Performance configuration is required.",
                    nameof(instance.Performance),
                    null,
                    ValidationSeverity.Error,
                    context.ContextPath));
            }

            return errors;
        }

        private IEnumerable<ValidationError> ValidateConfigurationConsistency(AnalysisConfiguration instance, ValidationContext context)
        {
            var errors = new List<ValidationError>();

            // Add cross-configuration validation logic here
            // For now, this is a placeholder for future consistency checks

            return errors;
        }
    }

    /// <summary>
    /// Validator for IgnoreConfiguration objects
    /// </summary>
    public class IgnoreConfigurationValidator : IValidator<IgnoreConfiguration>
    {
        public ValidationResult Validate(IgnoreConfiguration instance, ValidationContext context)
        {
            var errors = new List<ValidationError>();

            // Validate pattern collections
            errors.AddRange(ValidatePatternCollections(instance, context));

            // Validate pattern validity
            errors.AddRange(ValidatePatterns(instance, context));

            // Check for conflicts
            errors.AddRange(ValidatePatternConflicts(instance, context));

            return errors.Any() ? ValidationResult.Failure(errors, context.ContextPath) : ValidationResult.Success();
        }

        ValidationResult IValidator.Validate(object instance, ValidationContext context)
        {
            if (instance is not IgnoreConfiguration ignoreConfiguration)
            {
                var error = new ValidationError(
                    "VAL118",
                    "Expected IgnoreConfiguration instance.",
                    context.MemberName,
                    instance,
                    ValidationSeverity.Error,
                    context.ContextPath);

                return ValidationResult.Failure(error);
            }

            return Validate(ignoreConfiguration, context);
        }

        private IEnumerable<ValidationError> ValidatePatternCollections(IgnoreConfiguration instance, ValidationContext context)
        {
            var errors = new List<ValidationError>();

            if (instance.FilePatterns == null)
            {
                errors.Add(new ValidationError(
                    "VAL119",
                    "FilePatterns collection cannot be null.",
                    nameof(instance.FilePatterns),
                    null,
                    ValidationSeverity.Error,
                    context.ContextPath));
            }

            if (instance.SymbolPatterns == null)
            {
                errors.Add(new ValidationError(
                    "VAL120",
                    "SymbolPatterns collection cannot be null.",
                    nameof(instance.SymbolPatterns),
                    null,
                    ValidationSeverity.Error,
                    context.ContextPath));
            }

            if (instance.ProjectPatterns == null)
            {
                errors.Add(new ValidationError(
                    "VAL121",
                    "ProjectPatterns collection cannot be null.",
                    nameof(instance.ProjectPatterns),
                    null,
                    ValidationSeverity.Error,
                    context.ContextPath));
            }

            return errors;
        }

        private IEnumerable<ValidationError> ValidatePatterns(IgnoreConfiguration instance, ValidationContext context)
        {
            var errors = new List<ValidationError>();

            // Validate FilePatterns
            if (instance.FilePatterns != null)
            {
                foreach (var pattern in instance.FilePatterns)
                {
                    errors.AddRange(ValidateFilePattern(pattern, context));
                }
            }

            // Validate SymbolPatterns
            if (instance.SymbolPatterns != null)
            {
                foreach (var pattern in instance.SymbolPatterns)
                {
                    errors.AddRange(ValidateSymbolPattern(pattern, context));
                }
            }

            // Validate ProjectPatterns
            if (instance.ProjectPatterns != null)
            {
                foreach (var pattern in instance.ProjectPatterns)
                {
                    errors.AddRange(ValidateProjectPattern(pattern, context));
                }
            }

            return errors;
        }

        private IEnumerable<ValidationError> ValidateFilePattern(FilePattern pattern, ValidationContext context)
        {
            var errors = new List<ValidationError>();

            if (pattern == null)
            {
                errors.Add(new ValidationError(
                    "VAL122",
                    "FilePattern cannot be null.",
                    nameof(FilePattern),
                    null,
                    ValidationSeverity.Error,
                    context.ContextPath));
                return errors;
            }

            if (string.IsNullOrWhiteSpace(pattern.Pattern))
            {
                errors.Add(new ValidationError(
                    "VAL123",
                    "FilePattern.Pattern cannot be empty.",
                    nameof(pattern.Pattern),
                    pattern.Pattern,
                    ValidationSeverity.Error,
                    context.ContextPath));
            }
            else
            {
                // Validate pattern syntax
                if (!IsValidPattern(pattern.Pattern, pattern.Type))
                {
                    errors.Add(new ValidationError(
                        "VAL124",
                        $"Invalid FilePattern.Pattern syntax: {pattern.Pattern}",
                        nameof(pattern.Pattern),
                        pattern.Pattern,
                        ValidationSeverity.Error,
                        context.ContextPath));
                }
            }

            if (!Enum.IsDefined(typeof(PatternType), pattern.Type))
            {
                errors.Add(new ValidationError(
                    "VAL125",
                    $"Invalid PatternType value: {pattern.Type}",
                    nameof(pattern.Type),
                    pattern.Type,
                    ValidationSeverity.Error,
                    context.ContextPath));
            }

            return errors;
        }

        private IEnumerable<ValidationError> ValidateSymbolPattern(SymbolPattern pattern, ValidationContext context)
        {
            var errors = new List<ValidationError>();

            if (pattern == null)
            {
                errors.Add(new ValidationError(
                    "VAL126",
                    "SymbolPattern cannot be null.",
                    nameof(SymbolPattern),
                    null,
                    ValidationSeverity.Error,
                    context.ContextPath));
                return errors;
            }

            if (string.IsNullOrWhiteSpace(pattern.Pattern))
            {
                errors.Add(new ValidationError(
                    "VAL127",
                    "SymbolPattern.Pattern cannot be empty.",
                    nameof(pattern.Pattern),
                    pattern.Pattern,
                    ValidationSeverity.Error,
                    context.ContextPath));
            }

            return errors;
        }

        private IEnumerable<ValidationError> ValidateProjectPattern(ProjectPattern pattern, ValidationContext context)
        {
            var errors = new List<ValidationError>();

            if (pattern == null)
            {
                errors.Add(new ValidationError(
                    "VAL128",
                    "ProjectPattern cannot be null.",
                    nameof(ProjectPattern),
                    null,
                    ValidationSeverity.Error,
                    context.ContextPath));
                return errors;
            }

            if (string.IsNullOrWhiteSpace(pattern.Pattern))
            {
                errors.Add(new ValidationError(
                    "VAL129",
                    "ProjectPattern.Pattern cannot be empty.",
                    nameof(pattern.Pattern),
                    pattern.Pattern,
                    ValidationSeverity.Error,
                    context.ContextPath));
            }

            return errors;
        }

        private IEnumerable<ValidationError> ValidatePatternConflicts(IgnoreConfiguration instance, ValidationContext context)
        {
            var errors = new List<ValidationError>();

            // Check for duplicate patterns in FilePatterns
            if (instance.FilePatterns != null)
            {
                var duplicateFilePatterns = instance.FilePatterns
                    .Where(p => p != null && !string.IsNullOrEmpty(p.Pattern))
                    .GroupBy(p => p.Pattern.ToLowerInvariant())
                    .Where(g => g.Count() > 1)
                    .Select(g => g.Key);

                foreach (var duplicate in duplicateFilePatterns)
                {
                    errors.Add(new ValidationError(
                        "VAL130",
                        $"Duplicate file pattern found: {duplicate}",
                        nameof(instance.FilePatterns),
                        duplicate,
                        ValidationSeverity.Warning,
                        context.ContextPath));
                }
            }

            // Check for conflicting include/exclude patterns
            if (instance.FilePatterns != null)
            {
                var conflicts = instance.FilePatterns
                    .Where(p => p != null)
                    .GroupBy(p => p.Pattern.ToLowerInvariant())
                    .Where(g => g.Any(p => p.Include) && g.Any(p => !p.Include))
                    .Select(g => g.Key);

                foreach (var conflict in conflicts)
                {
                    errors.Add(new ValidationError(
                        "VAL131",
                        $"Conflicting include/exclude file pattern: {conflict}",
                        nameof(instance.FilePatterns),
                        conflict,
                        ValidationSeverity.Warning,
                        context.ContextPath));
                }
            }

            return errors;
        }

        private static bool IsValidPattern(string pattern, PatternType type)
        {
            if (string.IsNullOrWhiteSpace(pattern))
                return false;

            try
            {
                switch (type)
                {
                    case PatternType.Regex:
                        System.Text.RegularExpressions.Regex.IsMatch("", pattern);
                        return true;
                    case PatternType.Glob:
                        // Basic glob validation - ensure it has valid glob characters
                        return !pattern.Contains('\\'); // Backslashes not allowed in glob patterns
                    case PatternType.Exact:
                        return true; // Exact match patterns are always valid
                    default:
                        return false;
                }
            }
            catch
            {
                return false;
            }
        }
    }
}