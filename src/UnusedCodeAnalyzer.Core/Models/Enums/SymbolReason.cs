namespace UnusedCodeAnalyzer.Core.Models.Enums;

/// <summary>
/// Represents the reason why a symbol is considered unused.
/// </summary>
public enum SymbolReason
{
    /// <summary>
    /// No direct references found for the symbol
    /// </summary>
    NoReferences,

    /// <summary>
    /// The symbol is only referenced through reflection
    /// </summary>
    OnlyReflectionUsage,

    /// <summary>
    /// The symbol is only used via dependency injection container
    /// </summary>
    OnlyDependencyInjection,

    /// <summary>
    /// The symbol is only referenced in test projects
    /// </summary>
    OnlyInTests,

    /// <summary>
    /// The symbol is only used in specific build configurations
    /// </summary>
    ConditionalCompilation,

    /// <summary>
    /// The symbol is excluded by ignore configuration patterns
    /// </summary>
    ExcludedByPattern,

    /// <summary>
    /// The symbol is part of generated code
    /// </summary>
    GeneratedCode
}