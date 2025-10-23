using System;
using System.Collections.Generic;
using System.Linq;

namespace UnusedCodeAnalyzer.Common.Validation
{
    /// <summary>
    /// Represents the result of a validation operation
    /// </summary>
    public class ValidationResult
    {
        private readonly List<ValidationError> _errors = new();

        public bool IsValid => _errors.Count == 0;
        public IReadOnlyList<ValidationError> Errors => _errors.AsReadOnly();
        public string Context { get; set; }

        public ValidationResult()
        {
        }

        private ValidationResult(List<ValidationError> errors, string context = null)
        {
            _errors = errors ?? new List<ValidationError>();
            Context = context;
        }

        public static ValidationResult Success() => new ValidationResult();

        public static ValidationResult Failure(IEnumerable<ValidationError> errors, string context = null)
        {
            if (errors == null)
                throw new ArgumentNullException(nameof(errors));

            return new ValidationResult(errors.ToList(), context);
        }

        public static ValidationResult Failure(ValidationError error, string context = null)
        {
            if (error == null)
                throw new ArgumentNullException(nameof(error));

            return new ValidationResult(new List<ValidationError> { error }, context);
        }

        public ValidationResult Combine(ValidationResult other, string combinedContext = null)
        {
            if (other == null)
                throw new ArgumentNullException(nameof(other));

            var allErrors = new List<ValidationError>(Errors);
            allErrors.AddRange(other.Errors);

            return new ValidationResult(allErrors, combinedContext);
        }

        public ValidationResult WithContext(string context)
        {
            return IsValid ? this : new ValidationResult(Errors.ToList(), context);
        }

        /// <summary>
        /// Adds an error to the validation result.
        /// </summary>
        public void AddError(string message, string property = null)
        {
            var error = new ValidationError("VALIDATION_ERROR", message, property);
            _errors.Add(error);
        }

        /// <summary>
        /// Adds a warning to the validation result.
        /// </summary>
        public void AddWarning(string message, string property = null)
        {
            var warning = new ValidationError("VALIDATION_WARNING", message, property, null, ValidationSeverity.Warning);
            _errors.Add(warning);
        }
    }
}