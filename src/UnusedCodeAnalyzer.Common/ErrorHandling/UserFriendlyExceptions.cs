using System;
using System.IO;
using System.Text;

namespace UnusedCodeAnalyzer.Common.ErrorHandling;

/// <summary>
/// Base exception for user-friendly error messages.
/// </summary>
public abstract class UserFriendlyException : Exception
{
    /// <summary>
    /// Gets the user-friendly error message.
    /// </summary>
    public string UserFriendlyMessage { get; }

    /// <summary>
    /// Gets the error code for programmatic handling.
    /// </summary>
    public string ErrorCode { get; }

    /// <summary>
    /// Gets suggested actions for resolving the error.
    /// </summary>
    public string[] SuggestedActions { get; }

    /// <summary>
    /// Gets the error severity.
    /// </summary>
    public ErrorSeverity Severity { get; }

    protected UserFriendlyException(
        string userFriendlyMessage,
        string errorCode,
        string[] suggestedActions,
        ErrorSeverity severity = ErrorSeverity.Error,
        Exception? innerException = null)
        : base(userFriendlyMessage, innerException)
    {
        UserFriendlyMessage = userFriendlyMessage;
        ErrorCode = errorCode;
        SuggestedActions = suggestedActions ?? Array.Empty<string>();
        Severity = severity;
    }
}

/// <summary>
/// Exception for solution-related errors.
/// </summary>
public class SolutionException : UserFriendlyException
{
    public SolutionException(string solutionPath, string userFriendlyMessage, string[] suggestedActions, Exception? innerException = null)
        : base(userFriendlyMessage, $"SOLUTION_{GetErrorCode()}", suggestedActions, ErrorSeverity.Error, innerException)
    {
        SolutionPath = solutionPath;
    }

    public string SolutionPath { get; }

    private static string GetErrorCode()
    {
        return new Random().Next(1000, 9999).ToString();
    }
}

/// <summary>
/// Exception for project-related errors.
/// </summary>
public class ProjectException : UserFriendlyException
{
    public ProjectException(string projectPath, string userFriendlyMessage, string[] suggestedActions, Exception? innerException = null)
        : base(userFriendlyMessage, $"PROJECT_{GetErrorCode()}", suggestedActions, ErrorSeverity.Error, innerException)
    {
        ProjectPath = projectPath;
    }

    public string ProjectPath { get; }

    private static string GetErrorCode()
    {
        return new Random().Next(1000, 9999).ToString();
    }
}

/// <summary>
/// Exception for configuration-related errors.
/// </summary>
public class ConfigurationException : UserFriendlyException
{
    public ConfigurationException(string configPath, string userFriendlyMessage, string[] suggestedActions, Exception? innerException = null)
        : base(userFriendlyMessage, $"CONFIG_{GetErrorCode()}", suggestedActions, ErrorSeverity.Error, innerException)
    {
        ConfigurationPath = configPath;
    }

    public string ConfigurationPath { get; }

    private static string GetErrorCode()
    {
        return new Random().Next(1000, 9999).ToString();
    }
}

/// <summary>
/// Exception for file access errors.
/// </summary>
public class FileAccessException : UserFriendlyException
{
    public FileAccessException(string filePath, string operation, string[] suggestedActions, Exception? innerException = null)
        : base(CreateFileAccessMessage(filePath, operation), $"FILE_{GetErrorCode()}", suggestedActions, ErrorSeverity.Error, innerException)
    {
        FilePath = filePath;
        Operation = operation;
    }

    public string FilePath { get; }
    public string Operation { get; }

    private static string CreateFileAccessMessage(string filePath, string operation)
    {
        return $"Unable to {operation.ToLower()} file: {Path.GetFileName(filePath)}";
    }

    private static string GetErrorCode()
    {
        return new Random().Next(1000, 9999).ToString();
    }
}

/// <summary>
/// Exception for analysis performance errors.
/// </summary>
public class PerformanceException : UserFriendlyException
{
    public PerformanceException(string operation, TimeSpan elapsed, string userFriendlyMessage, string[] suggestedActions, Exception? innerException = null)
        : base(userFriendlyMessage, $"PERF_{GetErrorCode()}", suggestedActions, ErrorSeverity.Warning, innerException)
    {
        Operation = operation;
        ElapsedTime = elapsed;
    }

    public string Operation { get; }
    public TimeSpan ElapsedTime { get; }

    private static string GetErrorCode()
    {
        return new Random().Next(1000, 9999).ToString();
    }
}

/// <summary>
/// Exception for validation errors.
/// </summary>
public class ValidationException : UserFriendlyException
{
    public ValidationException(string itemName, string validationIssue, string[] suggestedActions, Exception? innerException = null)
        : base($"Validation failed for {itemName}: {validationIssue}", $"VALID_{GetErrorCode()}", suggestedActions, ErrorSeverity.Error, innerException)
    {
        ItemName = itemName;
        ValidationIssue = validationIssue;
    }

    public string ItemName { get; }
    public string ValidationIssue { get; }

    private static string GetErrorCode()
    {
        return new Random().Next(1000, 9999).ToString();
    }
}

/// <summary>
/// Error severity levels.
/// </summary>
public enum ErrorSeverity
{
    /// <summary>
    /// Informational message.
    /// </summary>
    Info,

    /// <summary>
    /// Warning that should be addressed but doesn't prevent operation.
    /// </summary>
    Warning,

    /// <summary>
    /// Error that prevents operation from completing.
    /// </summary>
    Error,

    /// <summary>
    /// Critical error that may require immediate attention.
    /// </summary>
    Critical
}