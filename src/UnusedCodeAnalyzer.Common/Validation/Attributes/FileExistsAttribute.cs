using System;
using System.IO;

namespace UnusedCodeAnalyzer.Common.Validation.Attributes
{
    /// <summary>
    /// Validates that a file path exists and points to a valid file
    /// </summary>
    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
    public class FileExistsAttribute : ValidationAttribute
    {
        private readonly string[] _allowedExtensions;

        public FileExistsAttribute(params string[] allowedExtensions)
        {
            ErrorCode = "VAL002";
            ErrorMessage = "The {0} field must be a valid file path.";
            _allowedExtensions = allowedExtensions;
        }

        protected override ValidationResult IsValid(object value, ValidationContext context)
        {
            if (value == null)
                return ValidationResult.Success(); // Use RequiredAttribute for null validation

            if (value is not string filePath)
            {
                var error = new ValidationError(
                    ErrorCode,
                    $"The {context.DisplayName} field must be a string representing a file path.",
                    context.MemberName,
                    value,
                    Severity,
                    context.ContextPath);

                return ValidationResult.Failure(error);
            }

            if (string.IsNullOrWhiteSpace(filePath))
            {
                var error = new ValidationError(
                    ErrorCode,
                    $"The {context.DisplayName} field cannot be empty.",
                    context.MemberName,
                    value,
                    Severity,
                    context.ContextPath);

                return ValidationResult.Failure(error);
            }

            try
            {
                var fullPath = Path.GetFullPath(filePath);

                if (!File.Exists(fullPath))
                {
                    var error = new ValidationError(
                        ErrorCode,
                        $"The file '{fullPath}' does not exist.",
                        context.MemberName,
                        value,
                        Severity,
                        context.ContextPath);

                    return ValidationResult.Failure(error);
                }

                // Check file extensions if specified
                if (_allowedExtensions != null && _allowedExtensions.Length > 0)
                {
                    var extension = Path.GetExtension(fullPath);
                    if (!Array.Exists(_allowedExtensions, ext =>
                        string.Equals(ext, extension, StringComparison.OrdinalIgnoreCase)))
                    {
                        var allowedExtensionsStr = string.Join(", ", _allowedExtensions);
                        var error = new ValidationError(
                            ErrorCode,
                            $"The file '{fullPath}' must have one of the following extensions: {allowedExtensionsStr}.",
                            context.MemberName,
                            value,
                            Severity,
                            context.ContextPath);

                        return ValidationResult.Failure(error);
                    }
                }
            }
            catch (Exception ex)
            {
                var error = new ValidationError(
                    ErrorCode,
                    $"The file path '{filePath}' is invalid: {ex.Message}",
                    context.MemberName,
                    value,
                    Severity,
                    context.ContextPath);

                return ValidationResult.Failure(error);
            }

            return ValidationResult.Success();
        }
    }
}