using System;

namespace UnusedCodeAnalyzer.Common.Validation.Attributes
{
    /// <summary>
    /// Specifies that a property or field is required
    /// </summary>
    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
    public class RequiredAttribute : ValidationAttribute
    {
        public RequiredAttribute()
        {
            ErrorCode = "VAL001";
            ErrorMessage = "The {0} field is required.";
        }

        protected override ValidationResult IsValid(object value, ValidationContext context)
        {
            if (value == null)
            {
                return ValidationResult.Success(); // Let base class handle null with error message
            }

            if (value is string stringValue && string.IsNullOrWhiteSpace(stringValue))
            {
                var error = new ValidationError(
                    ErrorCode,
                    $"The {context.DisplayName} field cannot be empty or whitespace.",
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