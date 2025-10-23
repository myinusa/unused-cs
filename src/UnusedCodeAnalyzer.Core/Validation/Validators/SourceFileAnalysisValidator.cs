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
    /// Validator for SourceFileAnalysis objects
    /// </summary>
    public class SourceFileAnalysisValidator : IValidator<SourceFileAnalysis>
    {
        public ValidationResult Validate(SourceFileAnalysis instance, ValidationContext context)
        {
            var errors = new List<ValidationError>();

            // Validate FilePath
            errors.AddRange(ValidateFilePath(instance, context));

            // Validate RelativePath
            errors.AddRange(ValidateRelativePath(instance, context));

            // Validate symbol counts
            errors.AddRange(ValidateSymbolCounts(instance, context));

            // Validate Status enum
            errors.AddRange(ValidateStatus(instance, context));

            // Validate collections
            errors.AddRange(ValidateCollections(instance, context));

            // Validate business rules
            errors.AddRange(ValidateBusinessRules(instance, context));

            return errors.Any() ? ValidationResult.Failure(errors, context.ContextPath) : ValidationResult.Success();
        }

        ValidationResult IValidator.Validate(object instance, ValidationContext context)
        {
            if (instance is not SourceFileAnalysis sourceFileAnalysis)
            {
                var error = new ValidationError(
                    "VAL064",
                    "Expected SourceFileAnalysis instance.",
                    context.MemberName,
                    instance,
                    ValidationSeverity.Error,
                    context.ContextPath);

                return ValidationResult.Failure(error);
            }

            return Validate(sourceFileAnalysis, context);
        }

        private IEnumerable<ValidationError> ValidateFilePath(SourceFileAnalysis instance, ValidationContext context)
        {
            var errors = new List<ValidationError>();

            if (string.IsNullOrEmpty(instance.FilePath))
            {
                errors.Add(new ValidationError(
                    "VAL065",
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
                            "VAL066",
                            $"Source file does not exist: {fullPath}",
                            nameof(instance.FilePath),
                            instance.FilePath,
                            ValidationSeverity.Warning,
                            context.ContextPath));
                    }
                    else if (!Path.GetExtension(fullPath).Equals(".cs", StringComparison.OrdinalIgnoreCase))
                    {
                        errors.Add(new ValidationError(
                            "VAL067",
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
                        "VAL068",
                        $"Invalid FilePath format: {ex.Message}",
                        nameof(instance.FilePath),
                        instance.FilePath,
                        ValidationSeverity.Error,
                        context.ContextPath));
                }
            }

            return errors;
        }

        private IEnumerable<ValidationError> ValidateRelativePath(SourceFileAnalysis instance, ValidationContext context)
        {
            var errors = new List<ValidationError>();

            if (string.IsNullOrEmpty(instance.RelativePath))
            {
                errors.Add(new ValidationError(
                    "VAL069",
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
                        "VAL070",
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
                        "VAL071",
                        $"RelativePath contains invalid characters: {instance.RelativePath}",
                        nameof(instance.RelativePath),
                        instance.RelativePath,
                        ValidationSeverity.Error,
                        context.ContextPath));
                }
            }

            return errors;
        }

        private IEnumerable<ValidationError> ValidateSymbolCounts(SourceFileAnalysis instance, ValidationContext context)
        {
            var errors = new List<ValidationError>();

            // Validate non-negative counts
            if (instance.TotalSymbols < 0)
            {
                errors.Add(new ValidationError(
                    "VAL072",
                    "TotalSymbols cannot be negative.",
                    nameof(instance.TotalSymbols),
                    instance.TotalSymbols,
                    ValidationSeverity.Error,
                    context.ContextPath));
            }

            if (instance.UsedSymbols < 0)
            {
                errors.Add(new ValidationError(
                    "VAL073",
                    "UsedSymbols cannot be negative.",
                    nameof(instance.UsedSymbols),
                    instance.UsedSymbols,
                    ValidationSeverity.Error,
                    context.ContextPath));
            }

            if (instance.UnusedSymbols < 0)
            {
                errors.Add(new ValidationError(
                    "VAL074",
                    "UnusedSymbols cannot be negative.",
                    nameof(instance.UnusedSymbols),
                    instance.UnusedSymbols,
                    ValidationSeverity.Error,
                    context.ContextPath));
            }

            // Validate count relationships
            if (instance.TotalSymbols < instance.UsedSymbols + instance.UnusedSymbols)
            {
                errors.Add(new ValidationError(
                    "VAL075",
                    $"TotalSymbols ({instance.TotalSymbols}) must be >= UsedSymbols ({instance.UsedSymbols}) + UnusedSymbols ({instance.UnusedSymbols}).",
                    nameof(instance.TotalSymbols),
                    instance.TotalSymbols,
                    ValidationSeverity.Error,
                    context.ContextPath));
            }

            // Check for inconsistencies with UnusedSymbolsList
            if (instance.UnusedSymbolsList != null)
            {
                var actualUnusedCount = instance.UnusedSymbolsList.Count;
                if (instance.UnusedSymbols != actualUnusedCount)
                {
                    errors.Add(new ValidationError(
                        "VAL076",
                        $"UnusedSymbols ({instance.UnusedSymbols}) does not match UnusedSymbolsList count ({actualUnusedCount}).",
                        nameof(instance.UnusedSymbols),
                        instance.UnusedSymbols,
                        ValidationSeverity.Warning,
                        context.ContextPath));
                }
            }

            return errors;
        }

        private IEnumerable<ValidationError> ValidateStatus(SourceFileAnalysis instance, ValidationContext context)
        {
            var errors = new List<ValidationError>();

            if (!Enum.IsDefined(typeof(FileAnalysisStatus), instance.Status))
            {
                errors.Add(new ValidationError(
                    "VAL077",
                    $"Invalid FileAnalysisStatus value: {instance.Status}",
                    nameof(instance.Status),
                    instance.Status,
                    ValidationSeverity.Error,
                    context.ContextPath));
            }

            return errors;
        }

        private IEnumerable<ValidationError> ValidateCollections(SourceFileAnalysis instance, ValidationContext context)
        {
            var errors = new List<ValidationError>();

            if (instance.UnusedSymbolsList != null)
            {
                // Validate that all unused symbols belong to this file
                foreach (var symbol in instance.UnusedSymbolsList)
                {
                    if (!string.IsNullOrEmpty(instance.FilePath) && !string.IsNullOrEmpty(symbol.FilePath))
                    {
                        var symbolFullPath = Path.GetFullPath(symbol.FilePath);
                        var fileFullPath = Path.GetFullPath(instance.FilePath);

                        if (!string.Equals(symbolFullPath, fileFullPath, StringComparison.OrdinalIgnoreCase))
                        {
                            errors.Add(new ValidationError(
                                "VAL078",
                                $"UnusedSymbol '{symbol.SymbolName}' FilePath '{symbol.FilePath}' does not match SourceFileAnalysis FilePath '{instance.FilePath}'.",
                                nameof(instance.UnusedSymbolsList),
                                symbol.SymbolName,
                                ValidationSeverity.Error,
                                context.ContextPath));
                        }
                    }
                }

                // Check for duplicate symbols
                var duplicateSymbols = instance.UnusedSymbolsList
                    .GroupBy(s => s.FullyQualifiedName)
                    .Where(g => g.Count() > 1)
                    .Select(g => g.Key);

                foreach (var duplicate in duplicateSymbols)
                {
                    errors.Add(new ValidationError(
                        "VAL079",
                        $"Duplicate unused symbol found: {duplicate}",
                        nameof(instance.UnusedSymbolsList),
                        duplicate,
                        ValidationSeverity.Warning,
                        context.ContextPath));
                }
            }

            if (instance.Exclusions != null)
            {
                var invalidExclusions = instance.Exclusions
                    .Where(e => string.IsNullOrWhiteSpace(e))
                    .ToList();

                foreach (var invalidExclusion in invalidExclusions)
                {
                    errors.Add(new ValidationError(
                        "VAL080",
                        "Exclusions collection cannot contain null or empty strings.",
                        nameof(instance.Exclusions),
                        invalidExclusion,
                        ValidationSeverity.Warning,
                        context.ContextPath));
                }
            }

            return errors;
        }

        private IEnumerable<ValidationError> ValidateBusinessRules(SourceFileAnalysis instance, ValidationContext context)
        {
            var errors = new List<ValidationError>();

            // Validate IsCompletelyUnused consistency
            if (instance.IsCompletelyUnused)
            {
                if (instance.UnusedSymbols == 0 && instance.TotalSymbols > 0)
                {
                    errors.Add(new ValidationError(
                        "VAL081",
                        "File is marked as completely unused but has no unused symbols.",
                        nameof(instance.IsCompletelyUnused),
                        instance.IsCompletelyUnused,
                        ValidationSeverity.Warning,
                        context.ContextPath));
                }

                if (instance.Status != FileAnalysisStatus.CompletelyUnused && instance.Status != FileAnalysisStatus.Analyzed)
                {
                    errors.Add(new ValidationError(
                        "VAL082",
                        $"File is marked as completely unused but has status '{instance.Status}'.",
                        nameof(instance.Status),
                        instance.Status,
                        ValidationSeverity.Warning,
                        context.ContextPath));
                }
            }

            // Validate status consistency
            if (instance.Status == FileAnalysisStatus.CompletelyUnused && !instance.IsCompletelyUnused)
            {
                errors.Add(new ValidationError(
                    "VAL083",
                    "File has CompletelyUnused status but IsCompletelyUnused is false.",
                    nameof(instance.Status),
                    instance.Status,
                    ValidationSeverity.Warning,
                    context.ContextPath));
            }

            if (instance.Status == FileAnalysisStatus.PartiallyUsed && (instance.UnusedSymbols == 0 || instance.UsedSymbols == 0))
            {
                errors.Add(new ValidationError(
                    "VAL084",
                    "File has PartiallyUsed status but should have both used and unused symbols.",
                    nameof(instance.Status),
                    instance.Status,
                    ValidationSeverity.Warning,
                    context.ContextPath));
            }

            if (instance.Status == FileAnalysisStatus.Analyzed && instance.TotalSymbols == 0)
            {
                errors.Add(new ValidationError(
                    "VAL085",
                    "File has Analyzed status but contains no symbols.",
                    nameof(instance.Status),
                    instance.Status,
                    ValidationSeverity.Info,
                    context.ContextPath));
            }

            // Validate file size expectations
            if (!string.IsNullOrEmpty(instance.FilePath) && File.Exists(instance.FilePath))
            {
                try
                {
                    var fileInfo = new FileInfo(instance.FilePath);
                    if (fileInfo.Length > 0 && instance.TotalSymbols == 0)
                    {
                        errors.Add(new ValidationError(
                            "VAL086",
                            $"File '{instance.RelativePath}' has content but no symbols were analyzed.",
                            nameof(instance.TotalSymbols),
                            instance.TotalSymbols,
                            ValidationSeverity.Info,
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
    }
}