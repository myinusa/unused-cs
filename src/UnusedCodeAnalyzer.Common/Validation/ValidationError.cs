using System;

namespace UnusedCodeAnalyzer.Common.Validation
{
    /// <summary>
    /// Represents a single validation error
    /// </summary>
    public class ValidationError
    {
        public string Code { get; init; }
        public string Message { get; init; }
        public string PropertyName { get; init; }
        public object AttemptedValue { get; init; }
        public ValidationSeverity Severity { get; init; }
        public string Context { get; init; }

        public ValidationError(string code, string message, string propertyName = null,
            object attemptedValue = null, ValidationSeverity severity = ValidationSeverity.Error,
            string context = null)
        {
            Code = code ?? throw new ArgumentNullException(nameof(code));
            Message = message ?? throw new ArgumentNullException(nameof(message));
            PropertyName = propertyName;
            AttemptedValue = attemptedValue;
            Severity = severity;
            Context = context;
        }

        public override string ToString()
        {
            var result = $"[{Severity}] {Code}: {Message}";

            if (!string.IsNullOrEmpty(PropertyName))
                result += $" (Property: {PropertyName})";

            if (!string.IsNullOrEmpty(Context))
                result += $" (Context: {Context})";

            return result;
        }
    }

    /// <summary>
    /// Severity levels for validation errors
    /// </summary>
    public enum ValidationSeverity
    {
        Info,
        Warning,
        Error,
        Critical
    }
}