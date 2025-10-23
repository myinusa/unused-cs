using Microsoft.Extensions.Logging;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

namespace UnusedCodeAnalyzer.Common.Logging;

/// <summary>
/// Provides cross-platform file path logging utilities with normalization and security considerations.
/// </summary>
public static class PathLogger
{
    private static readonly Regex WindowsPathRegex = new(@"^[A-Za-z]:\\", RegexOptions.Compiled);
    private static readonly Regex UnixPathRegex = new(@"^/", RegexOptions.Compiled);
    private static readonly Regex WindowsUncPathRegex = new(@"^\\\\", RegexOptions.Compiled);
    private static readonly char[] InvalidFileNameChars = Path.GetInvalidFileNameChars();
    private static readonly char[] InvalidPathChars = Path.GetInvalidPathChars();

    /// <summary>
    /// Logs a file path with cross-platform normalization and security sanitization.
    /// </summary>
    /// <param name="logger">The logger to use.</param>
    /// <param name="level">The log level.</param>
    /// <param name="path">The file path to log.</param>
    /// <param name="context">Additional context for the log entry.</param>
    public static void LogPath(this ILogger logger, LogLevel level, string path, Dictionary<string, object>? context = null)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            logger.Log(level, "Path: <null or empty>");
            return;
        }

        var normalizedPath = NormalizePathForLogging(path);
        var pathInfo = AnalyzePath(path, normalizedPath);

        var properties = new Dictionary<string, object>
        {
            ["OriginalPath"] = SanitizePath(path),
            ["NormalizedPath"] = normalizedPath,
            ["PathType"] = pathInfo.Type.ToString(),
            ["IsAbsolute"] = pathInfo.IsAbsolute,
            ["IsValid"] = pathInfo.IsValid
        };

        if (context != null)
        {
            foreach (var kvp in context)
            {
                properties[kvp.Key] = kvp.Value;
            }
        }

        // Add platform-specific information
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            properties["Platform"] = "Windows";
            properties["PathSeparator"] = "\\";
        }
        else
        {
            properties["Platform"] = "Unix";
            properties["PathSeparator"] = "/";
        }

        logger.Log(level, "Path analysis: {NormalizedPath} (Type: {PathType}, Absolute: {IsAbsolute}, Valid: {IsValid})",
            normalizedPath, pathInfo.Type, pathInfo.IsAbsolute, pathInfo.IsValid);

        // Log additional details if debug level
        if (level == LogLevel.Debug)
        {
            logger.LogDebug("Path details for {NormalizedPath}: {PathDetails}",
                normalizedPath, System.Text.Json.JsonSerializer.Serialize(properties));
        }
    }

    /// <summary>
    /// Logs a file operation with detailed path information.
    /// </summary>
    /// <param name="logger">The logger to use.</param>
    /// <param name="operation">The file operation being performed.</param>
    /// <param name="path">The file path.</param>
    /// <param name="result">The operation result.</param>
    /// <param name="context">Additional context.</param>
    public static void LogFileOperation(this ILogger logger, string operation, string path, bool result, Dictionary<string, object>? context = null)
    {
        var normalizedPath = NormalizePathForLogging(path);
        var pathInfo = AnalyzePath(path, normalizedPath);

        var properties = new Dictionary<string, object>
        {
            ["Operation"] = operation,
            ["Path"] = normalizedPath,
            ["PathType"] = pathInfo.Type.ToString(),
            ["Result"] = result,
            ["Success"] = result
        };

        if (context != null)
        {
            foreach (var kvp in context)
            {
                properties[kvp.Key] = kvp.Value;
            }
        }

        if (result)
        {
            logger.LogInformation("File operation successful: {Operation} on {Path}", operation, normalizedPath);
        }
        else
        {
            logger.LogWarning("File operation failed: {Operation} on {Path}", operation, normalizedPath);
        }

        // Log detailed information for debugging
        if (logger.IsEnabled(LogLevel.Debug))
        {
            logger.LogDebug("File operation details: {OperationDetails}",
                System.Text.Json.JsonSerializer.Serialize(properties));
        }
    }

    /// <summary>
    /// Logs file access information with security considerations.
    /// </summary>
    /// <param name="logger">The logger to use.</param>
    /// <param name="path">The file path being accessed.</param>
    /// <param name="accessType">The type of access (Read, Write, Execute).</param>
    /// <param name="result">The access result.</param>
    /// <param name="exception">Optional exception if access failed.</param>
    public static void LogFileAccess(this ILogger logger, string path, string accessType, bool result, Exception? exception = null)
    {
        var normalizedPath = NormalizePathForLogging(path);
        var pathInfo = AnalyzePath(path, normalizedPath);
        var isSecure = IsSecurePath(path);

        var logLevel = result ? LogLevel.Debug : LogLevel.Warning;
        var message = result
            ? $"File access successful: {accessType} on {normalizedPath}"
            : $"File access failed: {accessType} on {normalizedPath}";

        if (exception != null)
        {
            logLevel = LogLevel.Error;
            message += $" - Exception: {exception.Message}";
        }

        logger.Log(logLevel, message);

        // Log security-related information
        if (!isSecure && logger.IsEnabled(LogLevel.Warning))
        {
            logger.LogWarning("Security concern detected for path: {Path} - Path may be insecure", normalizedPath);
        }

        // Log detailed path analysis for debugging
        if (logger.IsEnabled(LogLevel.Debug))
        {
            var properties = new Dictionary<string, object>
            {
                ["Path"] = normalizedPath,
                ["AccessType"] = accessType,
                ["Result"] = result,
                ["PathType"] = pathInfo.Type.ToString(),
                ["IsAbsolute"] = pathInfo.IsAbsolute,
                ["IsValid"] = pathInfo.IsValid,
                ["IsSecure"] = isSecure
            };

            logger.LogDebug("File access details: {AccessDetails}",
                System.Text.Json.JsonSerializer.Serialize(properties));
        }
    }

    /// <summary>
    /// Logs directory traversal with path normalization.
    /// </summary>
    /// <param name="logger">The logger to use.</param>
    /// <param name="basePath">The base directory.</param>
    /// <param name="relativePath">The relative path to traverse.</param>
    /// <param name="resolvedPath">The resolved absolute path.</param>
    /// <param name="isWithinBase">Whether the resolved path is within the base directory.</param>
    public static void LogDirectoryTraversal(this ILogger logger, string basePath, string relativePath, string resolvedPath, bool isWithinBase)
    {
        var normalizedBase = NormalizePathForLogging(basePath);
        var normalizedRelative = NormalizePathForLogging(relativePath);
        var normalizedResolved = NormalizePathForLogging(resolvedPath);

        var properties = new Dictionary<string, object>
        {
            ["BasePath"] = normalizedBase,
            ["RelativePath"] = normalizedRelative,
            ["ResolvedPath"] = normalizedResolved,
            ["IsWithinBase"] = isWithinBase,
            ["TraversalSafe"] = isWithinBase
        };

        if (isWithinBase)
        {
            logger.LogDebug("Directory traversal safe: {RelativePath} resolved to {ResolvedPath} within {BasePath}",
                normalizedRelative, normalizedResolved, normalizedBase);
        }
        else
        {
            logger.LogWarning("Directory traversal security issue: {RelativePath} resolved to {ResolvedPath} outside {BasePath}",
                normalizedRelative, normalizedResolved, normalizedBase);
        }

        // Log detailed information for security auditing
        if (logger.IsEnabled(LogLevel.Debug))
        {
            logger.LogDebug("Directory traversal details: {TraversalDetails}",
                System.Text.Json.JsonSerializer.Serialize(properties));
        }
    }

    /// <summary>
    /// Normalizes a file path for logging purposes with cross-platform considerations.
    /// </summary>
    /// <param name="path">The path to normalize.</param>
    /// <returns>A normalized path suitable for logging.</returns>
    public static string NormalizePathForLogging(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return "<empty>";

        try
        {
            // Sanitize the path first
            var sanitized = SanitizePath(path);

            // Get full path if it's not already absolute
            var fullPath = Path.GetFullPath(sanitized);

            // Normalize directory separators based on current platform
            var normalizedPath = fullPath.Replace('\\', Path.DirectorySeparatorChar)
                                       .Replace('/', Path.DirectorySeparatorChar);

            // Remove redundant directory separators
            while (normalizedPath.Contains($"{Path.DirectorySeparatorChar}{Path.DirectorySeparatorChar}"))
            {
                normalizedPath = normalizedPath.Replace($"{Path.DirectorySeparatorChar}{Path.DirectorySeparatorChar}",
                                                      Path.DirectorySeparatorChar.ToString());
            }

            // Remove trailing separator (except for root paths)
            if (normalizedPath.Length > 1 && normalizedPath.EndsWith(Path.DirectorySeparatorChar))
            {
                normalizedPath = normalizedPath.TrimEnd(Path.DirectorySeparatorChar);
            }

            return normalizedPath;
        }
        catch (Exception ex)
        {
            // If normalization fails, return a sanitized version with error indication
            return $"<normalization error: {ex.Message}> - {SanitizePath(path)}";
        }
    }

    /// <summary>
    /// Sanitizes a file path to prevent log injection and ensure it's safe for logging.
    /// </summary>
    /// <param name="path">The path to sanitize.</param>
    /// <returns>A sanitized path safe for logging.</returns>
    public static string SanitizePath(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return "<empty>";

        try
        {
            // Remove null characters and control characters
            var sanitized = new string(path.Where(c => !char.IsControl(c) || char.IsWhiteSpace(c)).ToArray());

            // Replace potentially problematic characters
            sanitized = sanitized.Replace("\0", "<null>")
                               .Replace("\r", "\\r")
                               .Replace("\n", "\\n")
                               .Replace("\t", "\\t");

            // Limit length to prevent log flooding
            if (sanitized.Length > 1000)
            {
                sanitized = sanitized.Substring(0, 997) + "...";
            }

            return sanitized;
        }
        catch
        {
            return "<sanitization error>";
        }
    }

    /// <summary>
    /// Analyzes a path and returns information about it.
    /// </summary>
    /// <param name="originalPath">The original path.</param>
    /// <param name="normalizedPath">The normalized path.</param>
    /// <returns>Path analysis information.</returns>
    private static PathAnalysis AnalyzePath(string originalPath, string normalizedPath)
    {
        var result = new PathAnalysis
        {
            IsAbsolute = Path.IsPathRooted(originalPath),
            IsValid = IsValidPath(originalPath)
        };

        // Determine path type
        if (WindowsUncPathRegex.IsMatch(originalPath))
        {
            result.Type = PathType.WindowsUnc;
        }
        else if (WindowsPathRegex.IsMatch(originalPath))
        {
            result.Type = PathType.WindowsAbsolute;
        }
        else if (UnixPathRegex.IsMatch(originalPath))
        {
            result.Type = PathType.UnixAbsolute;
        }
        else if (originalPath.Contains("..") || originalPath.Contains("."))
        {
            result.Type = PathType.RelativeWithNavigation;
        }
        else
        {
            result.Type = PathType.Relative;
        }

        return result;
    }

    /// <summary>
    /// Checks if a path is valid according to the current platform's rules.
    /// </summary>
    /// <param name="path">The path to validate.</param>
    /// <returns>True if the path is valid, false otherwise.</returns>
    private static bool IsValidPath(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return false;

        try
        {
            // Check for invalid characters
            if (path.IndexOfAny(InvalidPathChars) >= 0)
                return false;

            // Additional platform-specific validation
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                // Windows-specific validation
                if (path.Length > 260 && !path.StartsWith(@"\\?\"))
                    return false;

                // Check for invalid drive letters
                var match = WindowsPathRegex.Match(path);
                if (match.Success && match.Index == 0)
                {
                    var driveLetter = path[0];
                    if (!char.IsLetter(driveLetter))
                        return false;
                }
            }

            return true;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Checks if a path is secure for access (no traversal attacks, no suspicious patterns).
    /// </summary>
    /// <param name="path">The path to check.</param>
    /// <returns>True if the path appears secure, false otherwise.</returns>
    private static bool IsSecurePath(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return false;

        try
        {
            // Check for directory traversal attacks
            if (path.Contains("..") || path.Contains("~/"))
                return false;

            // Check for suspicious patterns
            var suspiciousPatterns = new[]
            {
                "CON", "PRN", "AUX", "NUL",
                "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
                "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9"
            };

            var upperPath = path.ToUpperInvariant();
            foreach (var pattern in suspiciousPatterns)
            {
                if (upperPath.Contains(pattern))
                    return false;
            }

            return true;
        }
        catch
        {
            return false;
        }
    }
}

/// <summary>
/// Path analysis information.
/// </summary>
internal class PathAnalysis
{
    /// <summary>
    /// Gets or sets the type of path.
    /// </summary>
    public PathType Type { get; set; }

    /// <summary>
    /// Gets or sets whether the path is absolute.
    /// </summary>
    public bool IsAbsolute { get; set; }

    /// <summary>
    /// Gets or sets whether the path is valid.
    /// </summary>
    public bool IsValid { get; set; }
}

/// <summary>
/// Types of file paths.
/// </summary>
internal enum PathType
{
    /// <summary>
    /// Relative path without navigation.
    /// </summary>
    Relative,

    /// <summary>
    /// Relative path with navigation (contains .. or .).
    /// </summary>
    RelativeWithNavigation,

    /// <summary>
    /// Unix absolute path (starts with /).
    /// </summary>
    UnixAbsolute,

    /// <summary>
    /// Windows absolute path (starts with drive letter).
    /// </summary>
    WindowsAbsolute,

    /// <summary>
    /// Windows UNC path (starts with \\).
    /// </summary>
    WindowsUnc
}