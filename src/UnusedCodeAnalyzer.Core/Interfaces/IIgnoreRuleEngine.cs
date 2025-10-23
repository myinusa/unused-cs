using Microsoft.CodeAnalysis;
using UnusedCodeAnalyzer.Core.Models.Configuration;
using UnusedCodeAnalyzer.Core.Models.Enums;

namespace UnusedCodeAnalyzer.Core.Interfaces;

/// <summary>
/// Interface for evaluating ignore rules and exclusion patterns.
/// </summary>
public interface IIgnoreRuleEngine
{
    /// <summary>
    /// Determines if a symbol should be ignored based on ignore rules.
    /// </summary>
    /// <param name="symbol">The symbol to check.</param>
    /// <param name="configuration">The ignore configuration.</param>
    /// <returns>True if the symbol should be ignored, false otherwise.</returns>
    bool ShouldIgnoreSymbol(ISymbol symbol, IgnoreConfiguration configuration);

    /// <summary>
    /// Determines if a file should be ignored based on ignore rules.
    /// </summary>
    /// <param name="document">The document representing the file to check.</param>
    /// <param name="configuration">The ignore configuration.</param>
    /// <returns>True if the file should be ignored, along with the exclusion reason.</returns>
    (bool ShouldIgnore, ExclusionReason Reason) ShouldIgnoreFile(Document document, IgnoreConfiguration configuration);

    /// <summary>
    /// Determines if a project should be ignored based on ignore rules.
    /// </summary>
    /// <param name="project">The project to check.</param>
    /// <param name="configuration">The ignore configuration.</param>
    /// <returns>True if the project should be ignored, false otherwise.</returns>
    bool ShouldIgnoreProject(Project project, IgnoreConfiguration configuration);

    /// <summary>
    /// Evaluates reflection patterns to determine if a symbol might be accessed through reflection.
    /// </summary>
    /// <param name="symbol">The symbol to check.</param>
    /// <param name="configuration">The ignore configuration.</param>
    /// <returns>True if the symbol might be accessed through reflection.</returns>
    bool MatchesReflectionPattern(ISymbol symbol, IgnoreConfiguration configuration);

    /// <summary>
    /// Evaluates attribute patterns to determine if a symbol should be ignored based on its attributes.
    /// </summary>
    /// <param name="symbol">The symbol to check.</param>
    /// <param name="configuration">The ignore configuration.</param>
    /// <returns>True if the symbol should be ignored based on attributes.</returns>
    bool MatchesAttributePattern(ISymbol symbol, IgnoreConfiguration configuration);

    /// <summary>
    /// Gets all ignore reasons for a symbol.
    /// </summary>
    /// <param name="symbol">The symbol to check.</param>
    /// <param name="configuration">The ignore configuration.</param>
    /// <returns>A collection of reasons why the symbol should be ignored.</returns>
    IEnumerable<string> GetIgnoreReasons(ISymbol symbol, IgnoreConfiguration configuration);

    /// <summary>
    /// Tests ignore patterns against a sample file or symbol.
    /// </summary>
    /// <param name="pattern">The pattern to test.</param>
    /// <param name="testTarget">The target to test against.</param>
    /// <param name="configuration">The ignore configuration.</param>
    /// <returns>The result of the pattern test.</returns>
    PatternTestResult TestPattern(IPattern pattern, string testTarget, IgnoreConfiguration configuration);

    /// <summary>
    /// Validates ignore rules for consistency and potential conflicts.
    /// </summary>
    /// <param name="configuration">The ignore configuration to validate.</param>
    /// <returns>A list of validation warnings and errors.</returns>
    IEnumerable<string> ValidateIgnoreRules(IgnoreConfiguration configuration);

    /// <summary>
    /// Gets the effective ignore rules after merging and resolving conflicts.
    /// </summary>
    /// <param name="configuration">The ignore configuration.</param>
    /// <returns>The effective ignore rules.</returns>
    EffectiveIgnoreRules GetEffectiveRules(IgnoreConfiguration configuration);
}

/// <summary>
/// Represents the result of testing a pattern.
/// </summary>
public class PatternTestResult
{
    /// <summary>
    /// Gets or sets whether the pattern matches the target.
    /// </summary>
    public bool Matches { get; set; }

    /// <summary>
    /// Gets or sets the pattern that was tested.
    /// </summary>
    public string Pattern { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the target that was tested.
    /// </summary>
    public string Target { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the type of pattern.
    /// </summary>
    public PatternType PatternType { get; set; }

    /// <summary>
    /// Gets or sets whether this pattern includes or excludes.
    /// </summary>
    public bool Include { get; set; }

    /// <summary>
    /// Gets or sets additional details about the match.
    /// </summary>
    public string Details { get; set; } = string.Empty;
}

/// <summary>
/// Represents effective ignore rules after conflict resolution.
/// </summary>
public class EffectiveIgnoreRules
{
    /// <summary>
    /// Gets or sets the effective file patterns.
    /// </summary>
    public List<FilePattern> FilePatterns { get; set; } = new();

    /// <summary>
    /// Gets or sets the effective symbol patterns.
    /// </summary>
    public List<SymbolPattern> SymbolPatterns { get; set; } = new();

    /// <summary>
    /// Gets or sets the effective project patterns.
    /// </summary>
    public List<ProjectPattern> ProjectPatterns { get; set; } = new();

    /// <summary>
    /// Gets or sets the effective reflection patterns.
    /// </summary>
    public List<ReflectionPattern> ReflectionPatterns { get; set; } = new();

    /// <summary>
    /// Gets or sets the effective attribute patterns.
    /// </summary>
    public List<AttributePattern> AttributePatterns { get; set; } = new();

    /// <summary>
    /// Gets or sets any conflicts that were resolved.
    /// </summary>
    public List<string> ResolvedConflicts { get; set; } = new();

    /// <summary>
    /// Gets or sets any warnings about rule conflicts.
    /// </summary>
    public List<string> Warnings { get; set; } = new();
}