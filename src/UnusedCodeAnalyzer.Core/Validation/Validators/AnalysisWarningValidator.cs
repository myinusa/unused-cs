using System;
using System.Collections.Generic;
using System.Linq;
using UnusedCodeAnalyzer.Common.Validation;
using UnusedCodeAnalyzer.Core.Models.Analysis;

using UnusedCodeAnalyzer.Core.Models.Enums;
namespace UnusedCodeAnalyzer.Core.Validation.Validators
{
    /// <summary>
    /// Validator for AnalysisWarning objects
    /// </summary>
    public class AnalysisWarningValidator : IValidator<AnalysisWarning>
    {
        public ValidationResult Validate(AnalysisWarning instance, ValidationContext context)
        {
            var errors = new List<ValidationError>();

            // Validate Code
            errors.AddRange(ValidateCode(instance, context));

            // Validate Message
            errors.AddRange(ValidateMessage(instance, context));

            // Validate Severity enum
            errors.AddRange(ValidateSeverity(instance, context));

            // Validate file and project references
            errors.AddRange(ValidateReferences(instance, context));

            // Validate Context
            errors.AddRange(ValidateContext(instance, context));

            // Validate business rules
            errors.AddRange(ValidateBusinessRules(instance, context));

            return errors.Any() ? ValidationResult.Failure(errors, context.ContextPath) : ValidationResult.Success();
        }

        ValidationResult IValidator.Validate(object instance, ValidationContext context)
        {
            if (instance is not AnalysisWarning analysisWarning)
            {
                var error = new ValidationError(
                    "VAL158",
                    "Expected AnalysisWarning instance.",
                    context.MemberName,
                    instance,
                    ValidationSeverity.Error,
                    context.ContextPath);

                return ValidationResult.Failure(error);
            }

            return Validate(analysisWarning, context);
        }

        private IEnumerable<ValidationError> ValidateCode(AnalysisWarning instance, ValidationContext context)
        {
            var errors = new List<ValidationError>();

            if (string.IsNullOrWhiteSpace(instance.Code))
            {
                errors.Add(new ValidationError(
                    "VAL159",
                    "Warning Code is required.",
                    nameof(instance.Code),
                    instance.Code,
                    ValidationSeverity.Error,
                    context.ContextPath));
            }
            else
            {
                // Validate warning code format (should follow established pattern)
                if (!IsValidWarningCode(instance.Code))
                {
                    errors.Add(new ValidationError(
                        "VAL160",
                        $"Invalid warning code format: {instance.Code}. Expected format like 'WARN001', 'ERR002', etc.",
                        nameof(instance.Code),
                        instance.Code,
                        ValidationSeverity.Warning,
                        context.ContextPath));
                }
            }

            return errors;
        }

        private IEnumerable<ValidationError> ValidateMessage(AnalysisWarning instance, ValidationContext context)
        {
            var errors = new List<ValidationError>();

            if (string.IsNullOrWhiteSpace(instance.Message))
            {
                errors.Add(new ValidationError(
                    "VAL161",
                    "Warning Message is required.",
                    nameof(instance.Message),
                    instance.Message,
                    ValidationSeverity.Error,
                    context.ContextPath));
            }
            else
            {
                // Check message length
                if (instance.Message.Length > 1000)
                {
                    errors.Add(new ValidationError(
                        "VAL162",
                        "Warning message is too long (max 1000 characters).",
                        nameof(instance.Message),
                        instance.Message.Length,
                        ValidationSeverity.Warning,
                        context.ContextPath));
                }

                // Check for placeholder values
                if (instance.Message.Contains("{0}") || instance.Message.Contains("{1}"))
                {
                    errors.Add(new ValidationError(
                        "VAL163",
                        "Warning message contains unformatted placeholders.",
                        nameof(instance.Message),
                        instance.Message,
                        ValidationSeverity.Warning,
                        context.ContextPath));
                }
            }

            return errors;
        }

        private IEnumerable<ValidationError> ValidateSeverity(AnalysisWarning instance, ValidationContext context)
        {
            var errors = new List<ValidationError>();

            if (!Enum.IsDefined(typeof(WarningSeverity), instance.Severity))
            {
                errors.Add(new ValidationError(
                    "VAL164",
                    $"Invalid WarningSeverity value: {instance.Severity}",
                    nameof(instance.Severity),
                    instance.Severity,
                    ValidationSeverity.Error,
                    context.ContextPath));
            }

            return errors;
        }

        private IEnumerable<ValidationError> ValidateReferences(AnalysisWarning instance, ValidationContext context)
        {
            var errors = new List<ValidationError>();

            // Validate FilePath if provided
            if (!string.IsNullOrEmpty(instance.FilePath))
            {
                try
                {
                    var fullPath = System.IO.Path.GetFullPath(instance.FilePath);

                    // Check if it has a valid extension
                    var extension = System.IO.Path.GetExtension(fullPath).ToLowerInvariant();
                    var validExtensions = new[] { ".cs", ".vb", ".fs", ".sln", ".csproj", ".vbproj", ".fsproj" };

                    if (!validExtensions.Contains(extension))
                    {
                        errors.Add(new ValidationError(
                            "VAL165",
                            $"Warning FilePath has unexpected extension: {extension}",
                            nameof(instance.FilePath),
                            instance.FilePath,
                            ValidationSeverity.Info,
                            context.ContextPath));
                    }
                }
                catch (Exception ex)
                {
                    errors.Add(new ValidationError(
                        "VAL166",
                        $"Invalid FilePath format: {ex.Message}",
                        nameof(instance.FilePath),
                        instance.FilePath,
                        ValidationSeverity.Error,
                        context.ContextPath));
                }
            }

            // Validate ProjectName if provided
            if (!string.IsNullOrEmpty(instance.ProjectName))
            {
                if (string.IsNullOrWhiteSpace(instance.ProjectName))
                {
                    errors.Add(new ValidationError(
                        "VAL167",
                        "ProjectName cannot be whitespace.",
                        nameof(instance.ProjectName),
                        instance.ProjectName,
                        ValidationSeverity.Warning,
                        context.ContextPath));
                }
            }

            // Validate relationship between FilePath and ProjectName
            if (!string.IsNullOrEmpty(instance.FilePath) && string.IsNullOrEmpty(instance.ProjectName))
            {
                errors.Add(new ValidationError(
                    "VAL168",
                    "Warning has FilePath but no ProjectName - ProjectName should be provided when FilePath is specified.",
                    nameof(instance.ProjectName),
                    instance.ProjectName,
                    ValidationSeverity.Info,
                    context.ContextPath));
            }

            return errors;
        }

        private IEnumerable<ValidationError> ValidateContext(AnalysisWarning instance, ValidationContext context)
        {
            var errors = new List<ValidationError>();

            if (instance.Context != null)
            {
                // Validate that context doesn't contain circular references
                if (instance.Context.Values.Any(v => v == instance))
                {
                    errors.Add(new ValidationError(
                        "VAL169",
                        "Warning Context contains circular reference to the warning itself.",
                        nameof(instance.Context),
                        instance.Context,
                        ValidationSeverity.Error,
                        context.ContextPath));
                }

                // Check for null keys
                var nullKeys = instance.Context.Keys.Where(k => k == null).ToList();
                foreach (var nullKey in nullKeys)
                {
                    errors.Add(new ValidationError(
                        "VAL170",
                        "Warning Context cannot have null keys.",
                        nameof(instance.Context),
                        nullKey,
                        ValidationSeverity.Error,
                        context.ContextPath));
                }

                // Check for excessively large context values
                var largeValues = instance.Context
                    .Where(kvp => kvp.Value != null && kvp.Value.ToString().Length > 1000)
                    .ToList();

                foreach (var largeValue in largeValues)
                {
                    errors.Add(new ValidationError(
                        "VAL171",
                        $"Warning Context value for key '{largeValue.Key}' is too long (max 1000 characters).",
                        nameof(instance.Context),
                        largeValue.Key,
                        ValidationSeverity.Warning,
                        context.ContextPath));
                }
            }

            return errors;
        }

        private IEnumerable<ValidationError> ValidateBusinessRules(AnalysisWarning instance, ValidationContext context)
        {
            var errors = new List<ValidationError>();

            // Validate code-message consistency
            if (!string.IsNullOrEmpty(instance.Code) && !string.IsNullOrEmpty(instance.Message))
            {
                // Check if code matches expected severity prefix
                var codeUpper = instance.Code.ToUpperInvariant();
                if (codeUpper.StartsWith("ERR") && instance.Severity != WarningSeverity.Error)
                {
                    errors.Add(new ValidationError(
                        "VAL172",
                        $"Warning code '{instance.Code}' suggests Error severity but actual severity is {instance.Severity}.",
                        nameof(instance.Severity),
                        instance.Severity,
                        ValidationSeverity.Warning,
                        context.ContextPath));
                }

                if (codeUpper.StartsWith("WARN") && instance.Severity == WarningSeverity.Error)
                {
                    errors.Add(new ValidationError(
                        "VAL173",
                        $"Warning code '{instance.Code}' suggests Warning severity but actual severity is {instance.Severity}.",
                        nameof(instance.Severity),
                        instance.Severity,
                        ValidationSeverity.Warning,
                        context.ContextPath));
                }
            }

            // Validate contextual information
            if (instance.Context != null && instance.Context.Any())
            {
                // Check for common context keys
                var commonKeys = new[] { "LineNumber", "SymbolName", "ProjectPath", "AnalysisStep" };
                var hasContextualInfo = instance.Context.Keys.Any(k => commonKeys.Contains(k));

                if (!string.IsNullOrEmpty(instance.FilePath) && !hasContextualInfo)
                {
                    errors.Add(new ValidationError(
                        "VAL174",
                        "Warning references a file but lacks contextual information (LineNumber, SymbolName, etc.).",
                        nameof(instance.Context),
                        instance.Context,
                        ValidationSeverity.Info,
                        context.ContextPath));
                }
            }

            // Validate warning severity appropriateness
            if (instance.Severity == WarningSeverity.Error)
            {
                // Error warnings should typically have file references
                if (string.IsNullOrEmpty(instance.FilePath))
                {
                    errors.Add(new ValidationError(
                        "VAL175",
                        "Error-level warnings should typically reference a specific file.",
                        nameof(instance.FilePath),
                        instance.FilePath,
                        ValidationSeverity.Info,
                        context.ContextPath));
                }
            }

            return errors;
        }

        private static bool IsValidWarningCode(string code)
        {
            if (string.IsNullOrWhiteSpace(code))
                return false;

            // Expected format: PREFIX + NUMBERS (e.g., WARN001, ERR002, INFO003)
            var pattern = @"^[A-Z]+[0-9]+$";
            return System.Text.RegularExpressions.Regex.IsMatch(code, pattern);
        }
    }
}