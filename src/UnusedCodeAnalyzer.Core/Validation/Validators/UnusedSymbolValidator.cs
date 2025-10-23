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
    /// Validator for UnusedSymbol objects
    /// </summary>
    public class UnusedSymbolValidator : IValidator<UnusedSymbol>
    {
        public ValidationResult Validate(UnusedSymbol instance, ValidationContext context)
        {
            var errors = new List<ValidationError>();

            // Validate SymbolName
            errors.AddRange(ValidateSymbolName(instance, context));

            // Validate FullyQualifiedName
            errors.AddRange(ValidateFullyQualifiedName(instance, context));

            // Validate Kind enum
            errors.AddRange(ValidateKind(instance, context));

            // Validate Accessibility enum
            errors.AddRange(ValidateAccessibility(instance, context));

            // Validate FilePath
            errors.AddRange(ValidateFilePath(instance, context));

            // Validate LineNumber and ColumnNumber
            errors.AddRange(ValidatePosition(instance, context));

            // Validate Reason enum
            errors.AddRange(ValidateReason(instance, context));

            // Validate Confidence enum
            errors.AddRange(ValidateConfidence(instance, context));

            // Validate collections
            errors.AddRange(ValidateCollections(instance, context));

            // Validate business rules
            errors.AddRange(ValidateBusinessRules(instance, context));

            return errors.Any() ? ValidationResult.Failure(errors, context.ContextPath) : ValidationResult.Success();
        }

        ValidationResult IValidator.Validate(object instance, ValidationContext context)
        {
            if (instance is not UnusedSymbol unusedSymbol)
            {
                var error = new ValidationError(
                    "VAL041",
                    "Expected UnusedSymbol instance.",
                    context.MemberName,
                    instance,
                    ValidationSeverity.Error,
                    context.ContextPath);

                return ValidationResult.Failure(error);
            }

            return Validate(unusedSymbol, context);
        }

        private IEnumerable<ValidationError> ValidateSymbolName(UnusedSymbol instance, ValidationContext context)
        {
            var errors = new List<ValidationError>();

            if (string.IsNullOrWhiteSpace(instance.SymbolName))
            {
                errors.Add(new ValidationError(
                    "VAL042",
                    "SymbolName is required.",
                    nameof(instance.SymbolName),
                    instance.SymbolName,
                    ValidationSeverity.Error,
                    context.ContextPath));
            }
            else
            {
                // Validate symbol name format
                if (!IsValidSymbolName(instance.SymbolName))
                {
                    errors.Add(new ValidationError(
                        "VAL043",
                        $"Invalid SymbolName format: {instance.SymbolName}",
                        nameof(instance.SymbolName),
                        instance.SymbolName,
                        ValidationSeverity.Error,
                        context.ContextPath));
                }
            }

            return errors;
        }

        private IEnumerable<ValidationError> ValidateFullyQualifiedName(UnusedSymbol instance, ValidationContext context)
        {
            var errors = new List<ValidationError>();

            if (string.IsNullOrWhiteSpace(instance.FullyQualifiedName))
            {
                errors.Add(new ValidationError(
                    "VAL044",
                    "FullyQualifiedName is required.",
                    nameof(instance.FullyQualifiedName),
                    instance.FullyQualifiedName,
                    ValidationSeverity.Error,
                    context.ContextPath));
            }
            else
            {
                // Validate fully qualified name format
                if (!IsValidFullyQualifiedName(instance.FullyQualifiedName))
                {
                    errors.Add(new ValidationError(
                        "VAL045",
                        $"Invalid FullyQualifiedName format: {instance.FullyQualifiedName}",
                        nameof(instance.FullyQualifiedName),
                        instance.FullyQualifiedName,
                        ValidationSeverity.Error,
                        context.ContextPath));
                }

                // Ensure FullyQualifiedName contains SymbolName
                if (!string.IsNullOrEmpty(instance.SymbolName) &&
                    !instance.FullyQualifiedName.Contains(instance.SymbolName))
                {
                    errors.Add(new ValidationError(
                        "VAL046",
                        $"FullyQualifiedName '{instance.FullyQualifiedName}' must contain SymbolName '{instance.SymbolName}'.",
                        nameof(instance.FullyQualifiedName),
                        instance.FullyQualifiedName,
                        ValidationSeverity.Warning,
                        context.ContextPath));
                }
            }

            return errors;
        }

        private IEnumerable<ValidationError> ValidateKind(UnusedSymbol instance, ValidationContext context)
        {
            var errors = new List<ValidationError>();

            if (!Enum.IsDefined(typeof(SymbolKind), instance.Kind))
            {
                errors.Add(new ValidationError(
                    "VAL047",
                    $"Invalid SymbolKind value: {instance.Kind}",
                    nameof(instance.Kind),
                    instance.Kind,
                    ValidationSeverity.Error,
                    context.ContextPath));
            }

            return errors;
        }

        private IEnumerable<ValidationError> ValidateAccessibility(UnusedSymbol instance, ValidationContext context)
        {
            var errors = new List<ValidationError>();

            if (!Enum.IsDefined(typeof(Accessibility), instance.Accessibility))
            {
                errors.Add(new ValidationError(
                    "VAL048",
                    $"Invalid Accessibility value: {instance.Accessibility}",
                    nameof(instance.Accessibility),
                    instance.Accessibility,
                    ValidationSeverity.Error,
                    context.ContextPath));
            }

            return errors;
        }

        private IEnumerable<ValidationError> ValidateFilePath(UnusedSymbol instance, ValidationContext context)
        {
            var errors = new List<ValidationError>();

            if (string.IsNullOrEmpty(instance.FilePath))
            {
                errors.Add(new ValidationError(
                    "VAL049",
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
                            "VAL050",
                            $"Source file does not exist: {fullPath}",
                            nameof(instance.FilePath),
                            instance.FilePath,
                            ValidationSeverity.Warning,
                            context.ContextPath));
                    }
                    else if (!Path.GetExtension(fullPath).Equals(".cs", StringComparison.OrdinalIgnoreCase))
                    {
                        errors.Add(new ValidationError(
                            "VAL051",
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
                        "VAL052",
                        $"Invalid FilePath format: {ex.Message}",
                        nameof(instance.FilePath),
                        instance.FilePath,
                        ValidationSeverity.Error,
                        context.ContextPath));
                }
            }

            return errors;
        }

        private IEnumerable<ValidationError> ValidatePosition(UnusedSymbol instance, ValidationContext context)
        {
            var errors = new List<ValidationError>();

            if (instance.LineNumber <= 0)
            {
                errors.Add(new ValidationError(
                    "VAL053",
                    "LineNumber must be positive.",
                    nameof(instance.LineNumber),
                    instance.LineNumber,
                    ValidationSeverity.Error,
                    context.ContextPath));
            }

            if (instance.ColumnNumber < 0)
            {
                errors.Add(new ValidationError(
                    "VAL054",
                    "ColumnNumber cannot be negative.",
                    nameof(instance.ColumnNumber),
                    instance.ColumnNumber,
                    ValidationSeverity.Error,
                    context.ContextPath));
            }

            // Validate reasonable limits
            if (instance.LineNumber > 100000)
            {
                errors.Add(new ValidationError(
                    "VAL055",
                    "LineNumber exceeds reasonable limit (100,000 lines).",
                    nameof(instance.LineNumber),
                    instance.LineNumber,
                    ValidationSeverity.Warning,
                    context.ContextPath));
            }

            if (instance.ColumnNumber > 10000)
            {
                errors.Add(new ValidationError(
                    "VAL056",
                    "ColumnNumber exceeds reasonable limit (10,000 characters).",
                    nameof(instance.ColumnNumber),
                    instance.ColumnNumber,
                    ValidationSeverity.Warning,
                    context.ContextPath));
            }

            return errors;
        }

        private IEnumerable<ValidationError> ValidateReason(UnusedSymbol instance, ValidationContext context)
        {
            var errors = new List<ValidationError>();

            if (!Enum.IsDefined(typeof(SymbolReason), instance.Reason))
            {
                errors.Add(new ValidationError(
                    "VAL057",
                    $"Invalid SymbolReason value: {instance.Reason}",
                    nameof(instance.Reason),
                    instance.Reason,
                    ValidationSeverity.Error,
                    context.ContextPath));
            }

            return errors;
        }

        private IEnumerable<ValidationError> ValidateConfidence(UnusedSymbol instance, ValidationContext context)
        {
            var errors = new List<ValidationError>();

            if (!Enum.IsDefined(typeof(ConfidenceLevel), instance.Confidence))
            {
                errors.Add(new ValidationError(
                    "VAL058",
                    $"Invalid ConfidenceLevel value: {instance.Confidence}",
                    nameof(instance.Confidence),
                    instance.Confidence,
                    ValidationSeverity.Error,
                    context.ContextPath));
            }

            return errors;
        }

        private IEnumerable<ValidationError> ValidateCollections(UnusedSymbol instance, ValidationContext context)
        {
            var errors = new List<ValidationError>();

            if (instance.Attributes != null)
            {
                var invalidAttributes = instance.Attributes
                    .Where(attr => string.IsNullOrWhiteSpace(attr))
                    .ToList();

                foreach (var invalidAttr in invalidAttributes)
                {
                    errors.Add(new ValidationError(
                        "VAL059",
                        "Attributes collection cannot contain null or empty strings.",
                        nameof(instance.Attributes),
                        invalidAttr,
                        ValidationSeverity.Warning,
                        context.ContextPath));
                }
            }

            return errors;
        }

        private IEnumerable<ValidationError> ValidateBusinessRules(UnusedSymbol instance, ValidationContext context)
        {
            var errors = new List<ValidationError>();

            // Validate ContainingType relationship
            if (!string.IsNullOrEmpty(instance.ContainingType))
            {
                // Check if ContainingType is part of FullyQualifiedName
                if (!string.IsNullOrEmpty(instance.FullyQualifiedName) &&
                    instance.FullyQualifiedName.Contains("."))
                {
                    var expectedContainingType = string.Join(".",
                        instance.FullyQualifiedName.Split('.').SkipLast(1));

                    if (!instance.ContainingType.Equals(expectedContainingType, StringComparison.OrdinalIgnoreCase))
                    {
                        errors.Add(new ValidationError(
                            "VAL060",
                            $"ContainingType '{instance.ContainingType}' does not match FullyQualifiedName '{instance.FullyQualifiedName}'.",
                            nameof(instance.ContainingType),
                            instance.ContainingType,
                            ValidationSeverity.Warning,
                            context.ContextPath));
                    }
                }
            }

            // Validate accessibility relationships
            if (instance.Kind == SymbolKind.Constructor && instance.Accessibility == Accessibility.Private)
            {
                // Private constructors are often used for static classes or factory patterns
                // This is not necessarily an error, but worth noting
                errors.Add(new ValidationError(
                    "VAL061",
                    $"Private constructor detected. This may be intentional for static classes or factory patterns.",
                    nameof(instance.Accessibility),
                    instance.Accessibility,
                    ValidationSeverity.Info,
                    context.ContextPath));
            }

            // Validate reason-confidence relationships
            if (instance.Reason == SymbolReason.NoReferences && instance.Confidence != ConfidenceLevel.High)
            {
                errors.Add(new ValidationError(
                    "VAL062",
                    "Symbols with NoReferences should have High confidence level.",
                    nameof(instance.Confidence),
                    instance.Confidence,
                    ValidationSeverity.Warning,
                    context.ContextPath));
            }

            if (instance.Reason == SymbolReason.OnlyReflectionUsage && instance.Confidence == ConfidenceLevel.High)
            {
                errors.Add(new ValidationError(
                    "VAL063",
                    "Symbols with OnlyReflectionUsage should not have High confidence level.",
                    nameof(instance.Confidence),
                    instance.Confidence,
                    ValidationSeverity.Warning,
                    context.ContextPath));
            }

            return errors;
        }

        private static bool IsValidSymbolName(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return false;

            // Basic C# identifier validation
            return System.Text.RegularExpressions.Regex.IsMatch(name, @"^[a-zA-Z_][a-zA-Z0-9_]*$");
        }

        private static bool IsValidFullyQualifiedName(string fullName)
        {
            if (string.IsNullOrWhiteSpace(fullName))
                return false;

            // Fully qualified name can contain dots but must end with valid identifier
            var parts = fullName.Split('.');
            return parts.All(IsValidSymbolName) && parts.Length > 0;
        }
    }
}