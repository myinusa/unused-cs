namespace UnusedCodeAnalyzer.Core.Models.Enums;

/// <summary>
/// Represents the accessibility level of a symbol.
/// </summary>
public enum Accessibility
{
    /// <summary>
    /// The symbol is accessible from any code
    /// </summary>
    Public,

    /// <summary>
    /// The symbol is accessible only within the same assembly
    /// </summary>
    Internal,

    /// <summary>
    /// The symbol is accessible only within derived classes in the same assembly
    /// </summary>
    Protected,

    /// <summary>
    /// The symbol is accessible only within the containing type
    /// </summary>
    Private,

    /// <summary>
    /// The symbol is accessible within derived classes in any assembly
    /// </summary>
    ProtectedInternal,

    /// <summary>
    /// The symbol is accessible within derived classes in the same assembly
    /// </summary>
    PrivateProtected
}