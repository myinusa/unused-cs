using System;

namespace UnusedCodeAnalyzer.Common.Validation.Attributes
{
    /// <summary>
    /// Validates that a numeric value is positive (greater than zero)
    /// </summary>
    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
    public class PositiveAttribute : ValidationAttribute
    {
        public PositiveAttribute()
        {
            ErrorCode = "VAL004";
            ErrorMessage = "The {0} field must be positive.";
        }

        protected override ValidationResult IsValid(object value, ValidationContext context)
        {
            if (value == null)
                return ValidationResult.Success(); // Use RequiredAttribute for null validation

            decimal decimalValue;

            switch (value)
            {
                case int intValue:
                    decimalValue = intValue;
                    break;
                case long longValue:
                    decimalValue = longValue;
                    break;
                case float floatValue:
                    decimalValue = (decimal)floatValue;
                    break;
                case double doubleValue:
                    decimalValue = (decimal)doubleValue;
                    break;
                case decimal decimalVal:
                    decimalValue = decimalVal;
                    break;
                default:
                    var error = new ValidationError(
                        ErrorCode,
                        $"The {context.DisplayName} field must be a numeric value.",
                        context.MemberName,
                        value,
                        Severity,
                        context.ContextPath);

                    return ValidationResult.Failure(error);
            }

            if (decimalValue <= 0)
            {
                var error = new ValidationError(
                    ErrorCode,
                    $"The {context.DisplayName} field must be positive.",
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