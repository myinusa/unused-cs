using System;
using System.Text.RegularExpressions;

namespace UnusedCodeAnalyzer.Common.Validation.Attributes
{
    /// <summary>
    /// Validates that a string is a valid C# identifier
    /// </summary>
    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
    public class ValidCSharpIdentifierAttribute : ValidationAttribute
    {
        private static readonly Regex CSharpIdentifierRegex = new Regex(
            @"^[a-zA-Z_][a-zA-Z0-9_]*(\.[a-zA-Z_][a-zA-Z0-9_]*)*$",
            RegexOptions.Compiled);

        private readonly bool _allowQualifiedNames;

        public ValidCSharpIdentifierAttribute(bool allowQualifiedNames = false)
        {
            _allowQualifiedNames = allowQualifiedNames;
            ErrorCode = "VAL006";
            ErrorMessage = "The {0} field must be a valid C# identifier.";
        }

        protected override ValidationResult IsValid(object value, ValidationContext context)
        {
            if (value == null)
                return ValidationResult.Success(); // Use RequiredAttribute for null validation

            if (value is not string identifier)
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

            if (string.IsNullOrWhiteSpace(identifier))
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

            // Check if it's a valid C# identifier
            if (!CSharpIdentifierRegex.IsMatch(identifier))
            {
                var errorMessage = _allowQualifiedNames
                    ? $"The {context.DisplayName} field must be a valid C# identifier or qualified name (e.g., 'MyClass' or 'MyNamespace.MyClass')."
                    : $"The {context.DisplayName} field must be a valid C# identifier.";

                var error = new ValidationError(
                    ErrorCode,
                    errorMessage,
                    context.MemberName,
                    value,
                    Severity,
                    context.ContextPath);

                return ValidationResult.Failure(error);
            }

            // Check for C# reserved keywords if it's a simple identifier (not qualified)
            if (!_allowQualifiedNames || !identifier.Contains('.'))
            {
                if (IsCSharpKeyword(identifier))
                {
                    var error = new ValidationError(
                        ErrorCode,
                        $"The {context.DisplayName} field cannot be a C# reserved keyword: '{identifier}'.",
                        context.MemberName,
                        value,
                        Severity,
                        context.ContextPath);

                    return ValidationResult.Failure(error);
                }
            }

            return ValidationResult.Success();
        }

        private static bool IsCSharpKeyword(string identifier)
        {
            // List of C# reserved keywords
            var keywords = new[]
            {
                "abstract", "as", "base", "bool", "break", "byte", "case", "catch", "char", "checked",
                "class", "const", "continue", "decimal", "default", "delegate", "do", "double", "else",
                "enum", "event", "explicit", "extern", "false", "finally", "fixed", "float", "for",
                "foreach", "goto", "if", "implicit", "in", "int", "interface", "internal", "is", "lock",
                "long", "namespace", "new", "null", "object", "operator", "out", "override", "params",
                "private", "protected", "public", "readonly", "ref", "return", "sbyte", "sealed",
                "short", "sizeof", "stackalloc", "static", "string", "struct", "switch", "this",
                "throw", "true", "try", "typeof", "uint", "ulong", "unchecked", "unsafe", "ushort",
                "using", "virtual", "void", "volatile", "while", "async", "await", "nameof", "when",
                "where", "yield", "add", "alias", "ascending", "descending", "dynamic", "from",
                "get", "global", "group", "into", "join", "let", "orderby", "partial", "remove",
                "select", "set", "value", "var", "where"
            };

            return Array.Exists(keywords, keyword => string.Equals(keyword, identifier, StringComparison.OrdinalIgnoreCase));
        }
    }
}