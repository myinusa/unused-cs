namespace UnusedCodeAnalyzer.Core.Models.Enums;

/// <summary>
/// Represents the kind of symbol in C# code analysis.
/// </summary>
public enum SymbolKind
{
    /// <summary>
    /// A class type declaration
    /// </summary>
    Class,

    /// <summary>
    /// An interface type declaration
    /// </summary>
    Interface,

    /// <summary>
    /// A struct type declaration
    /// </summary>
    Struct,

    /// <summary>
    /// An enum type declaration
    /// </summary>
    Enum,

    /// <summary>
    /// A method declaration
    /// </summary>
    Method,

    /// <summary>
    /// A property declaration
    /// </summary>
    Property,

    /// <summary>
    /// A field declaration
    /// </summary>
    Field,

    /// <summary>
    /// An event declaration
    /// </summary>
    Event,

    /// <summary>
    /// A delegate type declaration
    /// </summary>
    Delegate,

    /// <summary>
    /// A constructor declaration
    /// </summary>
    Constructor,

    /// <summary>
    /// A destructor declaration
    /// </summary>
    Destructor
}