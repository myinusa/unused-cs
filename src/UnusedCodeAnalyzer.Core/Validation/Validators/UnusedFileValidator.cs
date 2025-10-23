using System;
using System.Collections.Generic;
using System.IO;
using UnusedCodeAnalyzer.Common.Validation;
using UnusedCodeAnalyzer.Core.Models.Analysis;
using System.Linq;
using UnusedCodeAnalyzer.Core.Models.Enums;
using UnusedCodeAnalyzer.Core.Models.Analysis;

namespace UnusedCodeAnalyzer.Core.Validation.Validators
{
    /// <summary>
    /// Validator for UnusedFile objects
    /// </summary>
    public class UnusedFileValidator : IValidator<UnusedFile>
    {
        public ValidationResult Validate(UnusedFile instance, ValidationContext context)
        {
            var errors = new List<ValidationError>();

            // Validate FilePath
            errors.AddRange(ValidateFilePath(instance, context));

            // Validate RelativePath
            errors.AddRange(ValidateRelativePath(instance, context));

            // Validate LastModified
            errors.AddRange(ValidateLastModified(instance, context));

            // Validate FileSize
            errors.AddRange(ValidateFileSize(instance, context));

            // Validate EstimatedLinesOfCode
            errors.AddRange(ValidateEstimatedLinesOfCode(instance, context));

            // Validate enums
            errors.AddRange(ValidateEnums(instance, context));

            // Validate collections
            errors.AddRange(ValidateCollections(instance, context));

            // Validate business rules
            errors.AddRange(ValidateBusinessRules(instance, context));

            return errors.Any() ? ValidationResult.Failure(errors, context.ContextPath) : ValidationResult.Success();
        }

        ValidationResult IValidator.Validate(object instance, ValidationContext context)
        {
            if (instance is not UnusedFile unusedFile)
            {
                var error = new ValidationError(
                    "VAL087",
                    "Expected UnusedFile instance.",
                    context.MemberName,
                    instance,
                    ValidationSeverity.Error,
                    context.ContextPath);

                return ValidationResult.Failure(error);
            }

            return Validate(unusedFile, context);
        }

        private IEnumerable<ValidationError> ValidateFilePath(UnusedFile instance, ValidationContext context)
        {
            var errors = new List<ValidationError>();

            if (string.IsNullOrEmpty(instance.FilePath))
            {
                errors.Add(new ValidationError(
                    "VAL088",
                    "FilePath is required.",
                    nameof(instance.FilePath),
                    instance.FilePath,
                    ValidationSeverity.Error,
                    context.ContextPath));
            }
            else
            {
                try
                {
                    var fullPath = Path.GetFullPath(instance.FilePath);

                    if (!File.Exists(fullPath))
                    {
                        errors.Add(new ValidationError(
                            "VAL089",
                            $"File does not exist: {fullPath}",
                            nameof(instance.FilePath),
                            instance.FilePath,
                            ValidationSeverity.Warning,
                            context.ContextPath));
                    }
                    else if (!Path.GetExtension(fullPath).Equals(".cs", StringComparison.OrdinalIgnoreCase))
                    {
                        errors.Add(new ValidationError(
                            "VAL090",
                            $"FilePath must be a C# file (.cs): {fullPath}",
                            nameof(instance.FilePath),
                            instance.FilePath,
                            ValidationSeverity.Warning,
                            context.ContextPath));
                    }
                }
                catch (Exception ex)
                {
                    errors.Add(new ValidationError(
                        "VAL091",
                        $"Invalid FilePath format: {ex.Message}",
                        nameof(instance.FilePath),
                        instance.FilePath,
                        ValidationSeverity.Error,
                        context.ContextPath));
                }
            }

            return errors;
        }

        private IEnumerable<ValidationError> ValidateRelativePath(UnusedFile instance, ValidationContext context)
        {
            var errors = new List<ValidationError>();

            if (string.IsNullOrEmpty(instance.RelativePath))
            {
                errors.Add(new ValidationError(
                    "VAL092",
                    "RelativePath is required.",
                    nameof(instance.RelativePath),
                    instance.RelativePath,
                    ValidationSeverity.Warning,
                    context.ContextPath));
            }
            else
            {
                // Check if RelativePath is actually relative
                if (Path.IsPathRooted(instance.RelativePath))
                {
                    errors.Add(new ValidationError(
                        "VAL093",
                        "RelativePath should be a relative path, not absolute.",
                        nameof(instance.RelativePath),
                        instance.RelativePath,
                        ValidationSeverity.Warning,
                        context.ContextPath));
                }

                // Check for invalid path characters
                var invalidChars = Path.GetInvalidPathChars();
                if (instance.RelativePath.Any(c => invalidChars.Contains(c)))
                {
                    errors.Add(new ValidationError(
                        "VAL094",
                        $"RelativePath contains invalid characters: {instance.RelativePath}",
                        nameof(instance.RelativePath),
                        instance.RelativePath,
                        ValidationSeverity.Error,
                        context.ContextPath));
                }
            }

            return errors;
        }

        private IEnumerable<ValidationError> ValidateLastModified(UnusedFile instance, ValidationContext context)
        {
            var errors = new List<ValidationError>();

            if (instance.LastModified == default)
            {
                errors.Add(new ValidationError(
                    "VAL095",
                    "LastModified must be set.",
                    nameof(instance.LastModified),
                    instance.LastModified,
                    ValidationSeverity.Warning,
                    context.ContextPath));
            }
            else
            {
                // Check for reasonable date ranges
                var now = DateTime.Now;
                var minDate = new DateTime(1990, 1, 1);

                if (instance.LastModified < minDate)
                {
                    errors.Add(new ValidationError(
                        "VAL096",
                        $"LastModified date is too old: {instance.LastModified}",
                        nameof(instance.LastModified),
                        instance.LastModified,
                        ValidationSeverity.Warning,
                        context.ContextPath));
                }

                if (instance.LastModified > now.AddDays(1))
                {
                    errors.Add(new ValidationError(
                        "VAL097",
                        $"LastModified date is in the future: {instance.LastModified}",
                        nameof(instance.LastModified),
                        instance.LastModified,
                        ValidationSeverity.Warning,
                        context.ContextPath));
                }
            }

            return errors;
        }

        private IEnumerable<ValidationError> ValidateFileSize(UnusedFile instance, ValidationContext context)
        {
            var errors = new List<ValidationError>();

            if (instance.FileSize < 0)
            {
                errors.Add(new ValidationError(
                    "VAL098",
                    "FileSize cannot be negative.",
                    nameof(instance.FileSize),
                    instance.FileSize,
                    ValidationSeverity.Error,
                    context.ContextPath));
            }

            if (instance.FileSize == 0)
            {
                errors.Add(new ValidationError(
                    "VAL099",
                    "FileSize is zero - file may be empty.",
                    nameof(instance.FileSize),
                    instance.FileSize,
                    ValidationSeverity.Info,
                    context.ContextPath));
            }

            // Validate against actual file size if file exists
            if (!string.IsNullOrEmpty(instance.FilePath) && File.Exists(instance.FilePath))
            {
                try
                {
                    var actualSize = new FileInfo(instance.FilePath).Length;
                    if (instance.FileSize != actualSize)
                    {
                        errors.Add(new ValidationError(
                            "VAL100",
                            $"FileSize ({instance.FileSize}) does not match actual file size ({actualSize}).",
                            nameof(instance.FileSize),
                            instance.FileSize,
                            ValidationSeverity.Warning,
                            context.ContextPath));
                    }
                }
                catch
                {
                    // Ignore file access errors for business rules
                }
            }

            return errors;
        }

        private IEnumerable<ValidationError> ValidateEstimatedLinesOfCode(UnusedFile instance, ValidationContext context)
        {
            var errors = new List<ValidationError>();

            if (instance.EstimatedLinesOfCode < 0)
            {
                errors.Add(new ValidationError(
                    "VAL101",
                    "EstimatedLinesOfCode cannot be negative.",
                    nameof(instance.EstimatedLinesOfCode),
                    instance.EstimatedLinesOfCode,
                    ValidationSeverity.Error,
                    context.ContextPath));
            }

            // Validate reasonable relationship between file size and lines of code
            if (instance.FileSize > 0 && instance.EstimatedLinesOfCode > 0)
            {
                var avgCharsPerLine = instance.FileSize / instance.EstimatedLinesOfCode;

                if (avgCharsPerLine < 10)
                {
                    errors.Add(new ValidationError(
                        "VAL102",
                        $"EstimatedLinesOfCode ({instance.EstimatedLinesOfCode}) seems too high for file size ({instance.FileSize} bytes).",
                        nameof(instance.EstimatedLinesOfCode),
                        instance.EstimatedLinesOfCode,
                        ValidationSeverity.Warning,
                        context.ContextPath));
                }
                else if (avgCharsPerLine > 1000)
                {
                    errors.Add(new ValidationError(
                        "VAL103",
                        $"EstimatedLinesOfCode ({instance.EstimatedLinesOfCode}) seems too low for file size ({instance.FileSize} bytes).",
                        nameof(instance.EstimatedLinesOfCode),
                        instance.EstimatedLinesOfCode,
                        ValidationSeverity.Warning,
                        context.ContextPath));
                }
            }

            return errors;
        }

        private IEnumerable<ValidationError> ValidateEnums(UnusedFile instance, ValidationContext context)
        {
            var errors = new List<ValidationError>();

            if (!Enum.IsDefined(typeof(FileCategory), instance.Category))
            {
                errors.Add(new ValidationError(
                    "VAL104",
                    $"Invalid FileCategory value: {instance.Category}",
                    nameof(instance.Category),
                    instance.Category,
                    ValidationSeverity.Error,
                    context.ContextPath));
            }

            if (!Enum.IsDefined(typeof(ExclusionReason), instance.ExclusionReason))
            {
                errors.Add(new ValidationError(
                    "VAL105",
                    $"Invalid ExclusionReason value: {instance.ExclusionReason}",
                    nameof(instance.ExclusionReason),
                    instance.ExclusionReason,
                    ValidationSeverity.Error,
                    context.ContextPath));
            }

            return errors;
        }

        private IEnumerable<ValidationError> ValidateCollections(UnusedFile instance, ValidationContext context)
        {
            var errors = new List<ValidationError>();

            if (instance.PotentialReferences != null)
            {
                var invalidReferences = instance.PotentialReferences
                    .Where(pr => string.IsNullOrWhiteSpace(pr))
                    .ToList();

                foreach (var invalidRef in invalidReferences)
                {
                    errors.Add(new ValidationError(
                        "VAL106",
                        "PotentialReferences cannot contain null or empty strings.",
                        nameof(instance.PotentialReferences),
                        invalidRef,
                        ValidationSeverity.Warning,
                        context.ContextPath));
                }

                // Check for duplicate references
                var duplicateReferences = instance.PotentialReferences
                    .Where(pr => !string.IsNullOrWhiteSpace(pr))
                    .GroupBy(pr => pr.ToLowerInvariant())
                    .Where(g => g.Count() > 1)
                    .Select(g => g.Key);

                foreach (var duplicate in duplicateReferences)
                {
                    errors.Add(new ValidationError(
                        "VAL107",
                        $"Duplicate potential reference found: {duplicate}",
                        nameof(instance.PotentialReferences),
                        duplicate,
                        ValidationSeverity.Warning,
                        context.ContextPath));
                }
            }

            return errors;
        }

        private IEnumerable<ValidationError> ValidateBusinessRules(UnusedFile instance, ValidationContext context)
        {
            var errors = new List<ValidationError>();

            // Validate category-exclusion consistency
            if (instance.Category == FileCategory.Generated && instance.ExclusionReason != ExclusionReason.GeneratedCode)
            {
                errors.Add(new ValidationError(
                    "VAL108",
                    "File is categorized as Generated but ExclusionReason is not GeneratedCode.",
                    nameof(instance.ExclusionReason),
                    instance.ExclusionReason,
                    ValidationSeverity.Warning,
                    context.ContextPath));
            }

            if (instance.Category == FileCategory.Test && instance.ExclusionReason != ExclusionReason.TestFile)
            {
                errors.Add(new ValidationError(
                    "VAL109",
                    "File is categorized as Test but ExclusionReason is not TestFile.",
                    nameof(instance.ExclusionReason),
                    instance.ExclusionReason,
                    ValidationSeverity.Warning,
                    context.ContextPath));
            }

            // Validate file path patterns
            if (!string.IsNullOrEmpty(instance.RelativePath))
            {
                var relativePathLower = instance.RelativePath.ToLowerInvariant();

                // Check if file path suggests generated code
                if (relativePathLower.Contains("generated") || relativePathLower.Contains("designer") ||
                    relativePathLower.EndsWith(".g.cs") || relativePathLower.EndsWith(".designer.cs"))
                {
                    if (instance.Category != FileCategory.Generated)
                    {
                        errors.Add(new ValidationError(
                            "VAL110",
                            $"File path '{instance.RelativePath}' suggests generated code but Category is not Generated.",
                            nameof(instance.Category),
                            instance.Category,
                            ValidationSeverity.Info,
                            context.ContextPath));
                    }
                }

                // Check if file path suggests test file
                if (relativePathLower.Contains("test") || relativePathLower.Contains("spec") ||
                    relativePathLower.EndsWith(".tests.cs") || relativePathLower.EndsWith(".test.cs"))
                {
                    if (instance.Category != FileCategory.Test)
                    {
                        errors.Add(new ValidationError(
                            "VAL111",
                            $"File path '{instance.RelativePath}' suggests test file but Category is not Test.",
                            nameof(instance.Category),
                            instance.Category,
                            ValidationSeverity.Info,
                            context.ContextPath));
                    }
                }
            }

            // Validate PotentialReferences logic
            if (instance.PotentialReferences != null && instance.PotentialReferences.Any())
            {
                if (instance.ExclusionReason == ExclusionReason.NotExcluded)
                {
                    errors.Add(new ValidationError(
                        "VAL112",
                        "File has potential references but is not excluded.",
                        nameof(instance.ExclusionReason),
                        instance.ExclusionReason,
                        ValidationSeverity.Info,
                        context.ContextPath));
                }
            }

            return errors;
        }
    }
}