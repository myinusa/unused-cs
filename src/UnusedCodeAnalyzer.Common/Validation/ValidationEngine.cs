using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace UnusedCodeAnalyzer.Common.Validation
{
    /// <summary>
    /// Main validation engine for validating objects and object graphs
    /// </summary>
    public class ValidationEngine
    {
        private readonly Dictionary<Type, IValidator> _validators;
        private readonly bool _enableCascadeValidation;
        private readonly ValidationOptions _options;

        public ValidationEngine(ValidationOptions options = null)
        {
            _options = options ?? new ValidationOptions();
            _enableCascadeValidation = _options.EnableCascadeValidation;
            _validators = new Dictionary<Type, IValidator>();

            RegisterBuiltInValidators();
        }

        /// <summary>
        /// Validates an object and returns the validation result
        /// </summary>
        public ValidationResult Validate(object instance, string contextPath = null)
        {
            if (instance == null)
                throw new ArgumentNullException(nameof(instance));

            var context = new ValidationContext(instance, contextPath: contextPath);
            return ValidateInternal(instance, context);
        }

        /// <summary>
        /// Validates an object of type T
        /// </summary>
        public ValidationResult Validate<T>(T instance, string contextPath = null) where T : class
        {
            return Validate(instance, contextPath);
        }

        /// <summary>
        /// Registers a custom validator for a specific type
        /// </summary>
        public void RegisterValidator<T>(IValidator<T> validator)
        {
            if (validator == null)
                throw new ArgumentNullException(nameof(validator));

            _validators[typeof(T)] = validator;
        }

        /// <summary>
        /// Registers a custom validator for a specific type
        /// </summary>
        public void RegisterValidator(Type type, IValidator validator)
        {
            if (type == null)
                throw new ArgumentNullException(nameof(type));
            if (validator == null)
                throw new ArgumentNullException(nameof(validator));

            _validators[type] = validator;
        }

        private ValidationResult ValidateInternal(object instance, ValidationContext context)
        {
            var errors = new List<ValidationError>();

            // Validate properties with attributes
            errors.AddRange(ValidateAttributes(instance, context));

            // Use custom validators if registered
            if (_validators.TryGetValue(instance.GetType(), out var validator))
            {
                var customResult = validator.Validate(instance, context);
                if (!customResult.IsValid)
                {
                    errors.AddRange(customResult.Errors);
                }
            }

            // Cascade validation if enabled
            if (_enableCascadeValidation)
            {
                errors.AddRange(ValidateChildObjects(instance, context));
            }

            return errors.Any() ? ValidationResult.Failure(errors, context.ContextPath) : ValidationResult.Success();
        }

        private IEnumerable<ValidationError> ValidateAttributes(object instance, ValidationContext context)
        {
            var type = instance.GetType();
            var errors = new List<ValidationError>();

            foreach (var property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                var validationAttributes = property.GetCustomAttributes<ValidationAttribute>(true);
                if (!validationAttributes.Any())
                    continue;

                var value = property.GetValue(instance);
                var propertyContext = new ValidationContext(
                    instance,
                    property.Name,
                    property.Name,
                    CombineContextPath(context.ContextPath, property.Name),
                    context.ServiceProvider);

                foreach (var attribute in validationAttributes)
                {
                    var result = attribute.Validate(value, propertyContext);
                    if (!result.IsValid)
                    {
                        errors.AddRange(result.Errors);
                    }
                }
            }

            return errors;
        }

        private IEnumerable<ValidationError> ValidateChildObjects(object instance, ValidationContext context)
        {
            var type = instance.GetType();
            var errors = new List<ValidationError>();

            foreach (var property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                var value = property.GetValue(instance);
                if (value == null)
                    continue;

                var propertyContextPath = CombineContextPath(context.ContextPath, property.Name);

                // Handle collections
                if (typeof(System.Collections.IEnumerable).IsAssignableFrom(property.PropertyType) &&
                    property.PropertyType != typeof(string))
                {
                    var index = 0;
                    foreach (var item in (System.Collections.IEnumerable)value)
                    {
                        if (item != null)
                        {
                            var itemContext = new ValidationContext(
                                item,
                                context.MemberName,
                                context.DisplayName,
                                $"{propertyContextPath}[{index}]",
                                context.ServiceProvider);

                            var itemResult = ValidateInternal(item, itemContext);
                            if (!itemResult.IsValid)
                            {
                                errors.AddRange(itemResult.Errors);
                            }
                        }
                        index++;
                    }
                }
                // Handle single objects
                else if (!IsSimpleType(property.PropertyType))
                {
                    var childContext = new ValidationContext(
                        value,
                        property.Name,
                        property.Name,
                        propertyContextPath,
                        context.ServiceProvider);

                    var childResult = ValidateInternal(value, childContext);
                    if (!childResult.IsValid)
                    {
                        errors.AddRange(childResult.Errors);
                    }
                }
            }

            return errors;
        }

        private static string CombineContextPath(string basePath, string propertyName)
        {
            return string.IsNullOrEmpty(basePath) ? propertyName : $"{basePath}.{propertyName}";
        }

        private static bool IsSimpleType(Type type)
        {
            return type.IsPrimitive ||
                   type.IsEnum ||
                   type == typeof(string) ||
                   type == typeof(decimal) ||
                   type == typeof(DateTime) ||
                   type == typeof(DateTimeOffset) ||
                   type == typeof(TimeSpan) ||
                   type == typeof(Guid);
        }

        private void RegisterBuiltInValidators()
        {
            // Register built-in validators for common types
            _validators[typeof(string)] = new StringValidator();
            _validators[typeof(int)] = new NumericValidator<int>();
            _validators[typeof(long)] = new NumericValidator<long>();
            _validators[typeof(double)] = new NumericValidator<double>();
            _validators[typeof(decimal)] = new NumericValidator<decimal>();
        }
    }

    /// <summary>
    /// Configuration options for validation
    /// </summary>
    public class ValidationOptions
    {
        public bool EnableCascadeValidation { get; set; } = true;
        public bool StopOnFirstError { get; set; } = false;
        public int MaxDepth { get; set; } = 10;
        public ValidationSeverity MinimumSeverity { get; set; } = ValidationSeverity.Warning;
    }

    /// <summary>
    /// Interface for custom validators
    /// </summary>
    public interface IValidator
    {
        ValidationResult Validate(object instance, ValidationContext context);
    }

    /// <summary>
    /// Generic interface for type-specific validators
    /// </summary>
    public interface IValidator<T> : IValidator
    {
        ValidationResult Validate(T instance, ValidationContext context);
    }

    // Built-in validators
    internal class StringValidator : IValidator<string>
    {
        public ValidationResult Validate(string instance, ValidationContext context)
        {
            return ValidationResult.Success();
        }

        ValidationResult IValidator.Validate(object instance, ValidationContext context)
        {
            return Validate((string)instance, context);
        }
    }

    internal class NumericValidator<T> : IValidator<T> where T : struct
    {
        public ValidationResult Validate(T instance, ValidationContext context)
        {
            return ValidationResult.Success();
        }

        ValidationResult IValidator.Validate(object instance, ValidationContext context)
        {
            return Validate((T)instance, context);
        }
    }
}