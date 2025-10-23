namespace UnusedCodeAnalyzer.Core.Models.Configuration;

/// <summary>
/// Represents options for analysis behavior.
/// </summary>
public class AnalysisOptions
{
    /// <summary>
    /// Gets or sets whether to include test projects in analysis.
    /// </summary>
    public bool IncludeTests { get; set; } = false;

    /// <summary>
    /// Gets or sets whether to exclude test projects from analysis.
    /// </summary>
    public bool ExcludeTestProjects { get; set; } = true;

    /// <summary>
    /// Gets or sets whether to analyze generated code.
    /// </summary>
    public bool AnalyzeGeneratedCode { get; set; } = false;

    /// <summary>
    /// Gets or sets whether to exclude generated code from analysis.
    /// </summary>
    public bool ExcludeGeneratedCode { get; set; } = true;

    /// <summary>
    /// Gets or sets whether to include private members in analysis.
    /// </summary>
    public bool IncludePrivateMembers { get; set; } = true;

    /// <summary>
    /// Gets or sets whether to include internal members in analysis.
    /// </summary>
    public bool IncludeInternalMembers { get; set; } = true;

    /// <summary>
    /// Gets or sets whether to analyze constructor methods.
    /// </summary>
    public bool AnalyzeConstructors { get; set; } = false;

    /// <summary>
    /// Gets or sets whether to analyze property accessors.
    /// </summary>
    public bool AnalyzePropertyAccessors { get; set; } = true;

    /// <summary>
    /// Gets or sets whether to analyze event handlers.
    /// </summary>
    public bool AnalyzeEventHandlers { get; set; } = true;

    /// <summary>
    /// Gets or sets whether to detect reflection usage.
    /// </summary>
    public bool DetectReflectionUsage { get; set; } = true;

    /// <summary>
    /// Gets or sets whether to detect dependency injection usage.
    /// </summary>
    public bool DetectDependencyInjection { get; set; } = true;

    /// <summary>
    /// Gets or sets whether to detect serialization usage.
    /// </summary>
    public bool DetectSerializationUsage { get; set; } = true;

    /// <summary>
    /// Gets or sets whether to analyze conditional compilation symbols.
    /// </summary>
    public bool AnalyzeConditionalCompilation { get; set; } = false;

    /// <summary>
    /// Gets or sets the maximum file size in bytes to analyze.
    /// </summary>
    public long MaxFileSizeBytes { get; set; } = 1024 * 1024; // 1MB

    /// <summary>
    /// Gets or sets the maximum number of lines per file to analyze.
    /// </summary>
    public int MaxLinesPerFile { get; set; } = 10000;

    /// <summary>
    /// Gets or sets the minimum confidence level for reporting unused symbols.
    /// </summary>
    public Models.Enums.ConfidenceLevel MinimumConfidenceLevel { get; set; } = Models.Enums.ConfidenceLevel.Medium;

    /// <summary>
    /// Gets or sets whether to be strict about reporting potentially used symbols.
    /// </summary>
    public bool StrictMode { get; set; } = false;

    /// <summary>
    /// Gets or sets the minimum accessibility level to analyze.
    /// </summary>
    public Models.Enums.Accessibility MinimumAccessibility { get; set; } = Models.Enums.Accessibility.Private;

    /// <summary>
    /// Gets or sets whether to include implicit usages in analysis.
    /// </summary>
    public bool IncludeImplicitUsages { get; set; } = false;

    /// <summary>
    /// Validates the analysis options according to data model rules.
    /// </summary>
    /// <returns>A list of validation errors, empty if valid.</returns>
    public List<string> Validate()
    {
        var errors = new List<string>();

        // MaxFileSizeBytes must be positive
        if (MaxFileSizeBytes <= 0)
        {
            errors.Add("MaxFileSizeBytes must be positive");
        }

        // MaxLinesPerFile must be positive
        if (MaxLinesPerFile <= 0)
        {
            errors.Add("MaxLinesPerFile must be positive");
        }

        // MinimumConfidenceLevel must be valid
        if (!Enum.IsDefined(typeof(Models.Enums.ConfidenceLevel), MinimumConfidenceLevel))
        {
            errors.Add($"MinimumConfidenceLevel must be a valid ConfidenceLevel value: {MinimumConfidenceLevel}");
        }

        // MinimumAccessibility must be valid
        if (!Enum.IsDefined(typeof(Models.Enums.Accessibility), MinimumAccessibility))
        {
            errors.Add($"MinimumAccessibility must be a valid Accessibility value: {MinimumAccessibility}");
        }

        // Logical consistency checks
        if (IncludeTests && ExcludeTestProjects)
        {
            errors.Add("Cannot have both IncludeTests and ExcludeTestProjects set to true");
        }

        if (AnalyzeGeneratedCode && ExcludeGeneratedCode)
        {
            errors.Add("Cannot have both AnalyzeGeneratedCode and ExcludeGeneratedCode set to true");
        }

        // Reasonable limits
        if (MaxFileSizeBytes > 100 * 1024 * 1024) // 100MB
        {
            errors.Add("MaxFileSizeBytes should not exceed 100MB for performance reasons");
        }

        if (MaxLinesPerFile > 100000)
        {
            errors.Add("MaxLinesPerFile should not exceed 100,000 for performance reasons");
        }

        return errors;
    }

    /// <summary>
    /// Gets whether the analysis options are valid.
    /// </summary>
    public bool IsValid => !Validate().Any();

    /// <summary>
    /// Creates a default analysis options configuration.
    /// </summary>
    public static AnalysisOptions Default => new()
    {
        IncludeTests = false,
        ExcludeTestProjects = true,
        AnalyzeGeneratedCode = false,
        ExcludeGeneratedCode = true,
        IncludePrivateMembers = true,
        IncludeInternalMembers = true,
        AnalyzeConstructors = false,
        AnalyzePropertyAccessors = true,
        AnalyzeEventHandlers = true,
        DetectReflectionUsage = true,
        DetectDependencyInjection = true,
        DetectSerializationUsage = true,
        AnalyzeConditionalCompilation = false,
        MaxFileSizeBytes = 1024 * 1024, // 1MB
        MaxLinesPerFile = 10000,
        MinimumConfidenceLevel = Models.Enums.ConfidenceLevel.Medium,
        StrictMode = false,
        MinimumAccessibility = Models.Enums.Accessibility.Private
    };
}