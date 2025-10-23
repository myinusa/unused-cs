using System;
using System.Collections.Generic;
using System.Linq;

namespace UnusedCodeAnalyzer.Common.Validation.Attributes
{
    /// <summary>
    /// Validates that a string is a valid .NET framework identifier
    /// </summary>
    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
    public class ValidDotNetFrameworkAttribute : ValidationAttribute
    {
        private static readonly HashSet<string> KnownFrameworks = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            // .NET Framework
            ".NETFramework,Version=v1.0",
            ".NETFramework,Version=v1.1",
            ".NETFramework,Version=v2.0",
            ".NETFramework,Version=v3.0",
            ".NETFramework,Version=v3.5",
            ".NETFramework,Version=v4.0",
            ".NETFramework,Version=v4.5",
            ".NETFramework,Version=v4.5.1",
            ".NETFramework,Version=v4.5.2",
            ".NETFramework,Version=v4.6",
            ".NETFramework,Version=v4.6.1",
            ".NETFramework,Version=v4.6.2",
            ".NETFramework,Version=v4.7",
            ".NETFramework,Version=v4.7.1",
            ".NETFramework,Version=v4.7.2",
            ".NETFramework,Version=v4.8",

            // .NET Core / .NET 5+
            "netcoreapp1.0",
            "netcoreapp1.1",
            "netcoreapp2.0",
            "netcoreapp2.1",
            "netcoreapp2.2",
            "netcoreapp3.0",
            "netcoreapp3.1",
            "net5.0",
            "net5.0-windows",
            "net6.0",
            "net6.0-android",
            "net6.0-ios",
            "net6.0-macos",
            "net6.0-tvos",
            "net6.0-windows",
            "net7.0",
            "net7.0-android",
            "net7.0-ios",
            "net7.0-macos",
            "net7.0-tvos",
            "net7.0-windows",
            "net8.0",
            "net8.0-android",
            "net8.0-ios",
            "net8.0-macos",
            "net8.0-tvos",
            "net8.0-windows",

            // Standard framework monikers
            "netstandard1.0",
            "netstandard1.1",
            "netstandard1.2",
            "netstandard1.3",
            "netstandard1.4",
            "netstandard1.5",
            "netstandard1.6",
            "netstandard2.0",
            "netstandard2.1"
        };

        public ValidDotNetFrameworkAttribute()
        {
            ErrorCode = "VAL007";
            ErrorMessage = "The {0} field must be a valid .NET framework identifier.";
        }

        protected override ValidationResult IsValid(object value, ValidationContext context)
        {
            if (value == null)
                return ValidationResult.Success(); // Use RequiredAttribute for null validation

            if (value is not string framework)
            {
                var error = new ValidationError(
                    ErrorCode,
                    $"The {context.DisplayName} field must be a string.",
                    context.MemberName,
                    value,
                    Severity,
                    context.ContextPath);

                return ValidationResult.Failure(error);
            }

            if (string.IsNullOrWhiteSpace(framework))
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

            // Check for known framework monikers
            if (KnownFrameworks.Contains(framework))
                return ValidationResult.Success();

            // Check for framework pattern: netXX[.Y][-os]
            if (IsValidFrameworkMoniker(framework))
                return ValidationResult.Success();

            // Check for full framework name pattern
            if (IsValidFullFrameworkName(framework))
                return ValidationResult.Success();

            var knownFrameworksStr = string.Join(", ", KnownFrameworks.Take(10)) + "...";
            var errorDetail = new ValidationError(
                ErrorCode,
                $"The {context.DisplayName} field '{framework}' is not a valid .NET framework identifier. Known frameworks include: {knownFrameworksStr}",
                context.MemberName,
                value,
                Severity,
                context.ContextPath);

            return ValidationResult.Failure(errorDetail);
        }

        private static bool IsValidFrameworkMoniker(string framework)
        {
            // Pattern: netXX[.Y][-os]
            // Examples: net6.0, net7.0-windows, net8.0-android
            var pattern = @"^net\d+(\.\d+)?(-[a-z]+)?$";
            return System.Text.RegularExpressions.Regex.IsMatch(framework, pattern, System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        }

        private static bool IsValidFullFrameworkName(string framework)
        {
            // Pattern: .NETFramework,Version=vX.Y
            // Example: .NETFramework,Version=v4.8
            var pattern = @"^\.NETFramework,Version=v\d+(\.\d+)?$";
            return System.Text.RegularExpressions.Regex.IsMatch(framework, pattern);
        }
    }
}