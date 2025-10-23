using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;

namespace UnusedCodeAnalyzer.Common.ErrorHandling;

/// <summary>
/// Provides user-friendly error message formatting and suggestions.
/// </summary>
public static class ErrorMessageFormatter
{
    private static readonly Dictionary<string, ErrorTemplate> _errorTemplates = new()
    {
        ["FileNotFound"] = new ErrorTemplate
        {
            Message = "The file '{0}' was not found.",
            Suggestions = new[]
            {
                "Verify the file path is correct",
                "Check if the file exists in the expected location",
                "Ensure you have read permissions for the directory"
            }
        },
        ["UnauthorizedAccess"] = new ErrorTemplate
        {
            Message = "Access denied when trying to '{0}' the file '{1}'.",
            Suggestions = new[]
            {
                "Run the tool with appropriate permissions",
                "Check if the file is not locked by another process",
                "Verify you have the necessary file system permissions"
            }
        },
        ["InvalidSolution"] = new ErrorTemplate
        {
            Message = "The solution file '{0}' is invalid or corrupted.",
            Suggestions = new[]
            {
                "Ensure the file has a .sln extension",
                "Try opening the solution in Visual Studio to verify it's valid",
                "Check if the solution file is complete and not truncated"
            }
        },
        ["ProjectLoadFailed"] = new ErrorTemplate
        {
            Message = "Failed to load project '{0}' from the solution.",
            Suggestions = new[]
            {
                "Ensure the project file (.csproj) exists",
                "Check if the project uses a supported .NET version",
                "Verify all required NuGet packages are restored"
            }
        },
        ["ConfigurationError"] = new ErrorTemplate
        {
            Message = "Configuration error in '{0}': {1}",
            Suggestions = new[]
            {
                "Check the configuration file syntax",
                "Verify all required settings are present",
                "Ensure configuration values are valid"
            }
        },
        ["AnalysisTimeout"] = new ErrorTemplate
        {
            Message = "Analysis timed out after '{0}'. The solution may be too large or complex.",
            Suggestions = new[]
            {
                "Try analyzing a smaller subset of projects",
                "Increase the timeout configuration",
                "Check if the solution has circular dependencies"
            }
        },
        ["OutOfMemory"] = new ErrorTemplate
        {
            Message = "Analysis ran out of memory while processing '{0}'.",
            Suggestions = new[]
            {
                "Try analyzing with increased memory limits",
                "Process projects individually instead of the entire solution",
                "Close other applications to free up memory"
            }
        },
        ["InvalidArguments"] = new ErrorTemplate
        {
            Message = "Invalid arguments provided: {0}",
            Suggestions = new[]
            {
                "Check the command syntax and try again",
                "Use '--help' to see available options",
                "Verify all required arguments are provided"
            }
        }
    };

    /// <summary>
    /// Formats an exception into a user-friendly message with suggestions.
    /// </summary>
    /// <param name="exception">The exception to format.</param>
    /// <param name="context">Additional context about when the error occurred.</param>
    /// <returns>A formatted error message with suggestions.</returns>
    public static string FormatException(Exception exception, string? context = null)
    {
        if (exception is UserFriendlyException userFriendlyException)
        {
            return FormatUserFriendlyException(userFriendlyException, context);
        }

        return FormatStandardException(exception, context);
    }

    /// <summary>
    /// Formats a user-friendly exception.
    /// </summary>
    private static string FormatUserFriendlyException(UserFriendlyException exception, string? context)
    {
        var builder = new StringBuilder();

        // Main error message
        builder.AppendLine($"❌ Error: {exception.UserFriendlyMessage}");
        builder.AppendLine($"   Code: {exception.ErrorCode}");

        // Add context if provided
        if (!string.IsNullOrEmpty(context))
        {
            builder.AppendLine($"   Context: {context}");
        }

        // Add suggestions
        if (exception.SuggestedActions.Length > 0)
        {
            builder.AppendLine();
            builder.AppendLine("💡 Suggestions:");
            foreach (var suggestion in exception.SuggestedActions)
            {
                builder.AppendLine($"   • {suggestion}");
            }
        }

        // Add technical details in verbose mode
        if (exception.InnerException != null)
        {
            builder.AppendLine();
            builder.AppendLine("🔍 Technical details:");
            builder.AppendLine($"   {exception.InnerException.GetType().Name}: {exception.InnerException.Message}");
        }

        return builder.ToString();
    }

    /// <summary>
    /// Formats a standard exception.
    /// </summary>
    private static string FormatStandardException(Exception exception, string? context)
    {
        var errorType = GetErrorType(exception);
        var template = _errorTemplates.GetValueOrDefault(errorType);

        var builder = new StringBuilder();

        // Main error message
        var message = template?.Message ?? exception.Message;
        builder.AppendLine($"❌ Error: {message}");

        // Add context if provided
        if (!string.IsNullOrEmpty(context))
        {
            builder.AppendLine($"   Context: {context}");
        }

        // Add specific suggestions based on exception type
        var suggestions = GetSuggestionsForException(exception, template);
        if (suggestions.Length > 0)
        {
            builder.AppendLine();
            builder.AppendLine("💡 Suggestions:");
            foreach (var suggestion in suggestions)
            {
                builder.AppendLine($"   • {suggestion}");
            }
        }

        // Add technical details
        builder.AppendLine();
        builder.AppendLine("🔍 Technical details:");
        builder.AppendLine($"   Exception: {exception.GetType().Name}");
        if (!string.IsNullOrEmpty(exception.Message))
        {
            builder.AppendLine($"   Message: {exception.Message}");
        }

        if (!string.IsNullOrEmpty(exception.StackTrace))
        {
            builder.AppendLine($"   Stack trace: {exception.StackTrace}");
        }

        return builder.ToString();
    }

    /// <summary>
    /// Gets the error type key for standard exceptions.
    /// </summary>
    private static string GetErrorType(Exception exception)
    {
        return exception switch
        {
            FileNotFoundException => "FileNotFound",
            UnauthorizedAccessException => "UnauthorizedAccess",
            DirectoryNotFoundException => "FileNotFound",
            IOException when exception.Message.Contains("access") => "UnauthorizedAccess",
            TimeoutException => "AnalysisTimeout",
            OutOfMemoryException => "OutOfMemory",
            ArgumentException => "InvalidArguments",
            InvalidOperationException => "ConfigurationError",
            _ => "Unknown"
        };
    }

    /// <summary>
    /// Gets suggestions for a specific exception.
    /// </summary>
    private static string[] GetSuggestionsForException(Exception exception, ErrorTemplate? template)
    {
        // Use template suggestions if available
        if (template?.Suggestions?.Length > 0)
        {
            return template.Suggestions;
        }

        // Fall back to default suggestions based on exception type
        return exception switch
        {
            FileNotFoundException => new[]
            {
                "Verify the file path is correct",
                "Check if the file exists in the expected location"
            },
            UnauthorizedAccessException => new[]
            {
                "Run the tool with appropriate permissions",
                "Check if the file is not locked by another process"
            },
            TimeoutException => new[]
            {
                "Try again with a larger timeout",
                "Check if the solution is extremely large",
                "Analyze projects individually"
            },
            OutOfMemoryException => new[]
            {
                "Try analyzing with increased memory limits",
                "Close other applications to free up memory",
                "Process the solution in smaller chunks"
            },
            ArgumentException => new[]
            {
                "Check the command syntax",
                "Use '--help' to see available options",
                "Verify all required arguments are provided"
            },
            _ => new[]
            {
                "Try running the command again",
                "Check if all inputs are valid",
                "Use '--verbose' flag for more details"
            }
        };
    }

    /// <summary>
    /// Creates a user-friendly message for file operations.
    /// </summary>
    public static string FormatFileError(string filePath, string operation, Exception exception)
    {
        var fileName = Path.GetFileName(filePath);
        var operationLower = operation.ToLowerInvariant();

        return exception switch
        {
            FileNotFoundException => $"The {fileName} file was not found. Please verify the file path and try again.",
            UnauthorizedAccessException => $"Access denied when trying to {operationLower} {fileName}. Please check file permissions.",
            DirectoryNotFoundException => $"The directory containing {fileName} was not found. Please verify the path.",
            IOException ioException when ioException.Message.Contains("being used") =>
                $"The {fileName} file is currently in use by another process. Please close any applications that might be using this file.",
            IOException => $"An error occurred while trying to {operationLower} {fileName}: {exception.Message}",
            _ => $"Unexpected error {operationLower.ToLower()} {fileName}: {exception.Message}"
        };
    }

    /// <summary>
    /// Creates a user-friendly message for solution analysis errors.
    /// </summary>
    public static string FormatSolutionError(string solutionPath, Exception exception)
    {
        var solutionName = Path.GetFileName(solutionPath);

        return exception switch
        {
            FileNotFoundException => $"Solution file '{solutionName}' not found. Please verify the path and ensure the .sln file exists.",
            UnauthorizedAccessException => $"Access denied to solution '{solutionName}'. Please check permissions and try running as administrator if needed.",
            InvalidOperationException when exception.Message.Contains("MSBuild") =>
                $"MSBuild workspace failed to load solution '{solutionName}'. Please ensure .NET SDK is properly installed.",
            _ => $"Failed to analyze solution '{solutionName}': {exception.Message}"
        };
    }

    /// <summary>
    /// Creates a user-friendly message for configuration errors.
    /// </summary>
    public static string FormatConfigurationError(string configPath, Exception exception)
    {
        var configFile = Path.GetFileName(configPath);

        return exception switch
        {
            FileNotFoundException => $"Configuration file '{configFile}' not found. Using default settings.",
            UnauthorizedAccessException => $"Cannot read configuration file '{configFile}'. Please check file permissions.",
            JsonException => $"Configuration file '{configFile}' contains invalid JSON. Please check the file syntax.",
            _ => $"Configuration error in '{configFile}': {exception.Message}"
        };
    }

    /// <summary>
    /// Error template for common error types.
    /// </summary>
    private class ErrorTemplate
    {
        public string Message { get; set; } = string.Empty;
        public string[] Suggestions { get; set; } = Array.Empty<string>();
    }
}