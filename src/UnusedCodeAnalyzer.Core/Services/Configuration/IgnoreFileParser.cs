using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;
using UnusedCodeAnalyzer.Core.Models.Configuration;
using UnusedCodeAnalyzer.Core.Models.Enums;

namespace UnusedCodeAnalyzer.Core.Services.Configuration;

/// <summary>
/// Service for parsing .unusedignore configuration files.
/// </summary>
public class IgnoreFileParser
{
    private readonly ILogger<IgnoreFileParser> _logger;
    private static readonly Regex CommentRegex = new(@"^\s*#.*$", RegexOptions.Compiled);
    private static readonly Regex SectionRegex = new(@"^\s*\[(.*?)\]\s*$", RegexOptions.Compiled);
    private static readonly Regex KeyValueRegex = new(@"^\s*(\w+)\s*=\s*(.*?)\s*$", RegexOptions.Compiled);
    private static readonly Regex PatternRegex = new(@"^\s*(.*?)\s*(?:#\s*(.*?))?\s*$", RegexOptions.Compiled);

    /// <summary>
    /// Initializes a new instance of the <see cref="IgnoreFileParser"/> class.
    /// </summary>
    /// <param name="logger">The logger.</param>
    public IgnoreFileParser(ILogger<IgnoreFileParser> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Parses a .unusedignore file and returns the configuration.
    /// </summary>
    /// <param name="filePath">Path to the .unusedignore file.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task that represents the parsing operation and contains the parsed configuration.</returns>
    public async Task<IgnoreConfiguration> ParseIgnoreFileAsync(
        string filePath,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            throw new ArgumentException("File path cannot be null or empty.", nameof(filePath));
        }

        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException($"Ignore file not found: {filePath}");
        }

        _logger.LogInformation("Parsing ignore file: {FilePath}", filePath);

        var lines = await File.ReadAllLinesAsync(filePath, cancellationToken);
        return ParseIgnoreLines(lines, filePath);
    }

    /// <summary>
    /// Parses ignore file content from a string.
    /// </summary>
    /// <param name="content">The content of the ignore file.</param>
    /// <param name="sourcePath">Optional source path for error reporting.</param>
    /// <returns>The parsed ignore configuration.</returns>
    public IgnoreConfiguration ParseIgnoreContent(string content, string? sourcePath = null)
    {
        if (string.IsNullOrWhiteSpace(content))
        {
            _logger.LogWarning("Empty ignore content provided, returning default configuration");
            return CreateDefaultIgnoreConfiguration();
        }

        var lines = content.Split('\n', '\r');
        return ParseIgnoreLines(lines, sourcePath ?? "<string>");
    }

    /// <summary>
    /// Validates ignore file syntax.
    /// </summary>
    /// <param name="filePath">Path to the .unusedignore file.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task that represents the validation operation and contains validation results.</returns>
    public async Task<IgnoreFileValidationResult> ValidateIgnoreFileAsync(
        string filePath,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            throw new ArgumentException("File path cannot be null or empty.", nameof(filePath));
        }

        if (!File.Exists(filePath))
        {
            return new IgnoreFileValidationResult
            {
                IsValid = false,
                Errors = new List<string> { $"File not found: {filePath}" }
            };
        }

        try
        {
            var lines = await File.ReadAllLinesAsync(filePath, cancellationToken);
            return ValidateIgnoreLines(lines, filePath);
        }
        catch (Exception ex)
        {
            return new IgnoreFileValidationResult
            {
                IsValid = false,
                Errors = new List<string> { $"Failed to read file: {ex.Message}" }
            };
        }
    }

    /// <summary>
    /// Generates a template .unusedignore file.
    /// </summary>
    /// <param name="includeComments">Whether to include descriptive comments.</param>
    /// <returns>The template content.</returns>
    public string GenerateTemplate(bool includeComments = true)
    {
        var lines = new List<string>();

        if (includeComments)
        {
            lines.Add("# Unused Code Analyzer Configuration");
            lines.Add("# This file specifies patterns to exclude from unused code analysis");
            lines.Add("#");
            lines.Add("# Pattern formats:");
            lines.Add("# - Glob patterns: **/*.g.cs, src/**/*.cs");
            lines.Add("# - Regex patterns: regex:^.*Controller$");
            lines.Add("# - Exact matches: exact:MyClass");
            lines.Add("# - Contains: contains:Test");
            lines.Add("# - Starts with: starts:I");
            lines.Add("# - Ends with: ends:Service");
            lines.Add("");
        }

        lines.Add("[Files]");
        lines.Add("# Generated files");
        lines.Add("**/*.g.cs");
        lines.Add("**/*.generated.cs");
        lines.Add("**/*.Designer.cs");
        lines.Add("");
        lines.Add("# Build outputs");
        lines.Add("obj/**");
        lines.Add("bin/**");
        lines.Add("");
        lines.Add("# Test files");
        lines.Add("**/*Test*.cs");
        lines.Add("**/*Tests*.cs");
        lines.Add("test/**");
        lines.Add("tests/**");
        lines.Add("");

        lines.Add("[Symbols]");
        lines.Add("# Common patterns to exclude");
        lines.Add("regex:^.*Controller$");
        lines.Add("regex:^.*Service$");
        lines.Add("regex:^.*Repository$");
        lines.Add("regex:^.*Helper$");
        lines.Add("");
        lines.Add("# Dependency injection patterns");
        lines.Add("regex:.*Injection$");
        lines.Add("regex:.*Factory$");
        lines.Add("");

        lines.Add("[Projects]");
        lines.Add("# Test projects");
        lines.Add("*.Test.csproj");
        lines.Add("*.Tests.csproj");
        lines.Add("test/**/*.csproj");
        lines.Add("");

        lines.Add("[Reflection]");
        lines.Add("# Symbols accessed through reflection");
        lines.Add("regex:.*Model$");
        lines.Add("regex:.*Entity$");
        lines.Add("");

        lines.Add("[Attributes]");
        lines.Add("# Exclude symbols with these attributes");
        lines.Add("SerializableAttribute");
        lines.Add("JsonSerializableAttribute");
        lines.Add("DataContractAttribute");
        lines.Add("");

        if (includeComments)
        {
            lines.Add("# Advanced configuration");
            lines.Add("[Options]");
            lines.Add("# Exclude test projects from analysis");
            lines.Add("ExcludeTestProjects=true");
            lines.Add("");
            lines.Add("# Exclude generated code");
            lines.Add("ExcludeGeneratedCode=true");
            lines.Add("");
            lines.Add("# Minimum confidence level (Low, Medium, High)");
            lines.Add("MinimumConfidenceLevel=Medium");
            lines.Add("");
        }

        return string.Join(Environment.NewLine, lines);
    }

    /// <summary>
    /// Parses ignore file lines into a configuration.
    /// </summary>
    private IgnoreConfiguration ParseIgnoreLines(string[] lines, string sourcePath)
    {
        var configuration = CreateDefaultIgnoreConfiguration();
        var currentSection = "Files";

        for (int lineNumber = 0; lineNumber < lines.Length; lineNumber++)
        {
            var line = lines[lineNumber];
            var trimmedLine = line.Trim();

            // Skip empty lines and comments
            if (string.IsNullOrWhiteSpace(trimmedLine) || CommentRegex.IsMatch(trimmedLine))
            {
                continue;
            }

            try
            {
                // Check for section header
                var sectionMatch = SectionRegex.Match(trimmedLine);
                if (sectionMatch.Success)
                {
                    currentSection = sectionMatch.Groups[1].Value;
                    _logger.LogTrace("Switched to section: {Section} at line {LineNumber}", currentSection, lineNumber + 1);
                    continue;
                }

                // Parse based on current section
                switch (currentSection.ToLowerInvariant())
                {
                    case "files":
                        ParseFilePattern(trimmedLine, configuration, sourcePath, lineNumber + 1);
                        break;

                    case "symbols":
                        ParseSymbolPattern(trimmedLine, configuration, sourcePath, lineNumber + 1);
                        break;

                    case "projects":
                        ParseProjectPattern(trimmedLine, configuration, sourcePath, lineNumber + 1);
                        break;

                    case "reflection":
                        ParseReflectionPattern(trimmedLine, configuration, sourcePath, lineNumber + 1);
                        break;

                    case "attributes":
                        ParseAttributePattern(trimmedLine, configuration, sourcePath, lineNumber + 1);
                        break;

                    case "options":
                        ParseOptions(trimmedLine, configuration, sourcePath, lineNumber + 1);
                        break;

                    default:
                        _logger.LogWarning("Unknown section '{Section}' at line {LineNumber} in {SourcePath}",
                            currentSection, lineNumber + 1, sourcePath);
                        break;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error parsing line {LineNumber} in {SourcePath}: {Line}",
                    lineNumber + 1, sourcePath, trimmedLine);
                // Continue parsing other lines
            }
        }

        _logger.LogInformation("Parsed {FilePatternCount} file patterns, {SymbolPatternCount} symbol patterns from {SourcePath}",
            configuration.FilePatterns.Count, configuration.SymbolPatterns.Count, sourcePath);

        return configuration;
    }

    /// <summary>
    /// Validates ignore file lines.
    /// </summary>
    private IgnoreFileValidationResult ValidateIgnoreLines(string[] lines, string sourcePath)
    {
        var errors = new List<string>();
        var warnings = new List<string>();

        for (int lineNumber = 0; lineNumber < lines.Length; lineNumber++)
        {
            var line = lines[lineNumber];
            var trimmedLine = line.Trim();

            // Skip empty lines and comments
            if (string.IsNullOrWhiteSpace(trimmedLine) || CommentRegex.IsMatch(trimmedLine))
            {
                continue;
            }

            // Check for invalid regex patterns
            if (trimmedLine.StartsWith("regex:"))
            {
                var pattern = trimmedLine.Substring(6);
                try
                {
                    _ = new Regex(pattern);
                }
                catch (RegexParseException ex)
                {
                    errors.Add($"Line {lineNumber + 1}: Invalid regex pattern '{pattern}': {ex.Message}");
                }
            }

            // Check for unsupported section names
            var sectionMatch = SectionRegex.Match(trimmedLine);
            if (sectionMatch.Success)
            {
                var sectionName = sectionMatch.Groups[1].Value;
                var validSections = new[] { "Files", "Symbols", "Projects", "Reflection", "Attributes", "Options" };
                if (!validSections.Contains(sectionName, StringComparer.OrdinalIgnoreCase))
                {
                    warnings.Add($"Line {lineNumber + 1}: Unknown section '{sectionName}'");
                }
            }
        }

        return new IgnoreFileValidationResult
        {
            IsValid = !errors.Any(),
            Errors = errors,
            Warnings = warnings
        };
    }

    /// <summary>
    /// Parses a file pattern line.
    /// </summary>
    private void ParseFilePattern(string line, IgnoreConfiguration configuration, string sourcePath, int lineNumber)
    {
        var pattern = ParsePatternLine(line, sourcePath, lineNumber);
        if (pattern != null)
        {
            configuration.FilePatterns.Add(new FilePattern
            {
                Pattern = pattern.Pattern,
                Type = pattern.Type,
                Include = pattern.Include,
                Description = pattern.Description
            });
        }
    }

    /// <summary>
    /// Parses a symbol pattern line.
    /// </summary>
    private void ParseSymbolPattern(string line, IgnoreConfiguration configuration, string sourcePath, int lineNumber)
    {
        var pattern = ParsePatternLine(line, sourcePath, lineNumber);
        if (pattern != null)
        {
            configuration.SymbolPatterns.Add(new SymbolPattern
            {
                Pattern = pattern.Pattern,
                Type = pattern.Type,
                Description = pattern.Description
            });
        }
    }

    /// <summary>
    /// Parses a project pattern line.
    /// </summary>
    private void ParseProjectPattern(string line, IgnoreConfiguration configuration, string sourcePath, int lineNumber)
    {
        var pattern = ParsePatternLine(line, sourcePath, lineNumber);
        if (pattern != null)
        {
            configuration.ProjectPatterns.Add(new ProjectPattern
            {
                Pattern = pattern.Pattern,
                Type = pattern.Type,
                Description = pattern.Description
            });
        }
    }

    /// <summary>
    /// Parses a reflection pattern line.
    /// </summary>
    private void ParseReflectionPattern(string line, IgnoreConfiguration configuration, string sourcePath, int lineNumber)
    {
        var pattern = ParsePatternLine(line, sourcePath, lineNumber);
        if (pattern != null)
        {
            configuration.ReflectionPatterns.Add(new ReflectionPattern
            {
                Pattern = pattern.Pattern,
                Type = pattern.Type,
                Description = pattern.Description
            });
        }
    }

    /// <summary>
    /// Parses an attribute pattern line.
    /// </summary>
    private void ParseAttributePattern(string line, IgnoreConfiguration configuration, string sourcePath, int lineNumber)
    {
        var pattern = ParsePatternLine(line, sourcePath, lineNumber);
        if (pattern != null)
        {
            configuration.AttributePatterns.Add(new AttributePattern
            {
                Pattern = pattern.Pattern,
                Type = pattern.Type,
                Description = pattern.Description
            });
        }
    }

    /// <summary>
    /// Parses a generic pattern line.
    /// </summary>
    private ParsedPattern? ParsePatternLine(string line, string sourcePath, int lineNumber)
    {
        var match = PatternRegex.Match(line);
        if (!match.Success)
        {
            _logger.LogWarning("Invalid pattern format at line {LineNumber} in {SourcePath}: {Line}",
                lineNumber, sourcePath, line);
            return null;
        }

        var patternText = match.Groups[1].Value.Trim();
        var comment = match.Groups[2].Value.Trim();

        if (string.IsNullOrEmpty(patternText))
        {
            return null;
        }

        // Parse pattern type and value
        var (patternType, patternValue) = ParsePatternType(patternText);

        return new ParsedPattern
        {
            Pattern = patternValue,
            Type = patternType,
            Include = false, // Default to exclude patterns in ignore files
            Description = comment
        };
    }

    /// <summary>
    /// Parses pattern type and value from a pattern string.
    /// </summary>
    private (PatternType Type, string Value) ParsePatternType(string patternText)
    {
        if (patternText.StartsWith("regex:", StringComparison.OrdinalIgnoreCase))
        {
            return (PatternType.Regex, patternText.Substring(6));
        }
        else if (patternText.StartsWith("exact:", StringComparison.OrdinalIgnoreCase))
        {
            return (PatternType.Exact, patternText.Substring(6));
        }
        else if (patternText.StartsWith("contains:", StringComparison.OrdinalIgnoreCase))
        {
            return (PatternType.Contains, patternText.Substring(9));
        }
        else if (patternText.StartsWith("starts:", StringComparison.OrdinalIgnoreCase))
        {
            return (PatternType.StartsWith, patternText.Substring(7));
        }
        else if (patternText.StartsWith("ends:", StringComparison.OrdinalIgnoreCase))
        {
            return (PatternType.EndsWith, patternText.Substring(5));
        }
        else
        {
            // Default to glob pattern
            return (PatternType.Glob, patternText);
        }
    }

    /// <summary>
    /// Parses options section lines.
    /// </summary>
    private void ParseOptions(string line, IgnoreConfiguration configuration, string sourcePath, int lineNumber)
    {
        var match = KeyValueRegex.Match(line);
        if (!match.Success)
        {
            _logger.LogWarning("Invalid option format at line {LineNumber} in {SourcePath}: {Line}",
                lineNumber, sourcePath, line);
            return;
        }

        var key = match.Groups[1].Value;
        var value = match.Groups[2].Value;

        // Options would be handled if the configuration supported them
        // For now, just log the parsed option
        _logger.LogDebug("Parsed option: {Key} = {Value}", key, value);
    }

    /// <summary>
    /// Creates a default ignore configuration.
    /// </summary>
    private IgnoreConfiguration CreateDefaultIgnoreConfiguration()
    {
        return new IgnoreConfiguration
        {
            FilePatterns = new List<FilePattern>(),
            SymbolPatterns = new List<SymbolPattern>(),
            ProjectPatterns = new List<ProjectPattern>(),
            ReflectionPatterns = new List<ReflectionPattern>(),
            AttributePatterns = new List<AttributePattern>()
        };
    }

    /// <summary>
    /// Represents a parsed pattern from an ignore file.
    /// </summary>
    private class ParsedPattern
    {
        public string Pattern { get; set; } = string.Empty;
        public PatternType Type { get; set; }
        public bool Include { get; set; }
        public string Description { get; set; } = string.Empty;
    }
}

/// <summary>
/// Result of validating an ignore file.
/// </summary>
public class IgnoreFileValidationResult
{
    /// <summary>
    /// Gets or sets whether the file is valid.
    /// </summary>
    public bool IsValid { get; set; }

    /// <summary>
    /// Gets or sets the list of errors found.
    /// </summary>
    public List<string> Errors { get; set; } = new();

    /// <summary>
    /// Gets or sets the list of warnings found.
    /// </summary>
    public List<string> Warnings { get; set; } = new();
}