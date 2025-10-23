using System;

namespace UnusedCodeAnalyzer.Common.Validation.Attributes
{
    /// <summary>
    /// Validates that a value is a valid enum value of the specified type
    /// </summary>
    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
    public class ValidEnumAttribute : ValidationAttribute
    {
        private readonly Type _enumType;

        public ValidEnumAttribute(Type enumType)
        {
            _enumType = enumType ?? throw new ArgumentNullException(nameof(enumType));
            ErrorCode = "VAL005";
            ErrorMessage = $"The {{0}} field must be a valid {_enumType.Name} value.";
        }

        protected override ValidationResult IsValid(object value, ValidationContext context)
        {
            if (value == null)
                return ValidationResult.Success(); // Use RequiredAttribute for null validation

            if (!_enumType.IsEnum)
            {
                var error = new ValidationError(
                    ErrorCode,
                    $"The type {_enumType.Name} is not an enum.",
                    context.MemberName,
                    value,
                    Severity,
                    context.ContextPath);

                return ValidationResult.Failure(error);
            }

            // Handle string values that should be converted to enum
            if (value is string stringValue)
            {
                if (!Enum.TryParse(_enumType, stringValue, true, out var enumValue))
                {
                    var validValues = string.Join(", ", Enum.GetNames(_enumType));
                    var error = new ValidationError(
                        ErrorCode,
                        $"The {context.DisplayName} field must be a valid {_enumType.Name} value. Valid values are: {validValues}.",
                        context.MemberName,
                        value,
                        Severity,
                        context.ContextPath);

                    return ValidationResult.Failure(error);
                }

                return ValidationResult.Success();
            }

            // Check if the value is a valid enum value
            if (!Enum.IsDefined(_enumType, value))
            {
                var validValues = string.Join(", ", Enum.GetNames(_enumType));
                var error = new ValidationError(
                    ErrorCode,
                    $"The {context.DisplayName} field must be a valid {_enumType.Name} value. Valid values are: {validValues}.",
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