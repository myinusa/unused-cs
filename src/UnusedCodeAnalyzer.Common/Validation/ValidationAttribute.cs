using System;

namespace UnusedCodeAnalyzer.Common.Validation
{
    /// <summary>
    /// Base class for all validation attributes
    /// </summary>
    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = true)]
    public abstract class ValidationAttribute : Attribute
    {
        public string ErrorMessage { get; set; }
        public string ErrorCode { get; set; }
        public ValidationSeverity Severity { get; set; } = ValidationSeverity.Error;

        protected virtual ValidationResult IsValid(object value, ValidationContext context)
        {
            throw new NotImplementedException("IsValid method must be implemented in derived classes");
        }

        public ValidationResult Validate(object value, ValidationContext context)
        {
            if (context == null)
                throw new ArgumentNullException(nameof(context));

            var result = IsValid(value, context);

            if (!result.IsValid && !string.IsNullOrEmpty(ErrorMessage))
            {
                var formattedMessage = FormatErrorMessage(context.DisplayName, value);
                var error = new ValidationError(
                    ErrorCode ?? GetType().Name,
                    formattedMessage,
                    context.MemberName,
                    value,
                    Severity,
                    context.ContextPath);

                return ValidationResult.Failure(error);
            }

            return result;
        }

        protected virtual string FormatErrorMessage(string displayName, object value)
        {
            return string.Format(ErrorMessage, displayName, value);
        }
    }

    /// <summary>
    /// Context information for validation operations
    /// </summary>
    public class ValidationContext
    {
        public object Instance { get; }
        public string MemberName { get; }
        public string DisplayName { get; }
        public string ContextPath { get; }
        public IServiceProvider ServiceProvider { get; }

        public ValidationContext(object instance, string memberName = null,
            string displayName = null, string contextPath = null,
            IServiceProvider serviceProvider = null)
        {
            Instance = instance ?? throw new ArgumentNullException(nameof(instance));
            MemberName = memberName;
            DisplayName = displayName ?? memberName;
            ContextPath = contextPath;
            ServiceProvider = serviceProvider;
        }
    }
}