using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.Extensions.Logging;
using System.Text.RegularExpressions;
using UnusedCodeAnalyzer.Core.Interfaces;
using UnusedCodeAnalyzer.Core.Models.Enums;
using UnusedCodeAnalyzer.Common.Logging;

namespace UnusedCodeAnalyzer.Core.Services.Analysis;

/// <summary>
/// Service for detecting dynamic code access patterns to reduce false positives.
/// </summary>
public class DynamicAccessDetector : IDynamicAccessDetector
{
    private readonly ILogger<DynamicAccessDetector> _logger;
    private Regex[] _reflectionPatterns;
    private Regex[] _dependencyInjectionPatterns;
    private Regex[] _serializationPatterns;

    /// <summary>
    /// Initializes a new instance of the <see cref="DynamicAccessDetector"/> class.
    /// </summary>
    /// <param name="logger">The logger.</param>
    public DynamicAccessDetector(ILogger<DynamicAccessDetector> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        InitializePatterns();
    }

    /// <summary>
    /// Detects reflection usage for a symbol.
    /// </summary>
    /// <param name="symbol">The symbol to check.</param>
    /// <param name="compilation">The compilation containing the symbol.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the detection operation and contains reflection usage info.</returns>
    public async Task<ReflectionUsageInfo?> DetectReflectionUsageAsync(
        ISymbol symbol,
        Compilation compilation,
        CancellationToken cancellationToken = default)
    {
        if (symbol == null || compilation == null)
        {
            return null;
        }

        try
        {
            _logger.LogDebug("Checking reflection usage for symbol: {SymbolName}", symbol.Name);

            var usageInfo = new ReflectionUsageInfo
            {
                SymbolName = symbol.Name,
                FullyQualifiedName = GetFullyQualifiedName(symbol)
            };

            // Check for reflection patterns in symbol declaration and attributes
            var symbolSyntaxReferences = await FindSymbolSyntaxReferencesAsync(symbol, compilation, cancellationToken);

            foreach (var syntax in symbolSyntaxReferences)
            {
                if (syntax.SyntaxTree != null)
                {
                    var sourceText = await syntax.SyntaxTree.GetTextAsync(cancellationToken);
                    var sourceCode = sourceText.ToString();

                    // Check for reflection patterns
                    usageInfo.HasReflectionUsage |= CheckReflectionPatterns(sourceCode, symbol);
                    usageInfo.HasStringBasedAccess |= CheckStringBasedAccess(sourceCode, symbol);
                    usageInfo.HasTypeBasedAccess |= CheckTypeBasedAccess(sourceCode, symbol);
                }
            }

            // Check attributes that indicate reflection usage
            usageInfo.HasReflectionAttributes |= CheckReflectionAttributes(symbol);

            if (usageInfo.HasAnyReflectionUsage)
            {
                usageInfo.Confidence = CalculateReflectionConfidence(usageInfo);
                _logger.LogDebug(
                    "Detected reflection usage for {SymbolName} with confidence {Confidence}",
                    symbol.Name,
                    usageInfo.Confidence);
            }

            return usageInfo.HasAnyReflectionUsage ? usageInfo : null;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error detecting reflection usage for symbol: {SymbolName}", symbol.Name);
            return null;
        }
    }

    /// <summary>
    /// Detects dependency injection usage for a symbol.
    /// </summary>
    /// <param name="symbol">The symbol to check.</param>
    /// <param name="compilation">The compilation containing the symbol.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the detection operation and contains DI usage info.</returns>
    public async Task<DependencyInjectionUsageInfo?> DetectDependencyInjectionUsageAsync(
        ISymbol symbol,
        Compilation compilation,
        CancellationToken cancellationToken = default)
    {
        if (symbol == null || compilation == null)
        {
            return null;
        }

        try
        {
            _logger.LogDebug("Checking dependency injection usage for symbol: {SymbolName}", symbol.Name);

            var usageInfo = new DependencyInjectionUsageInfo
            {
                SymbolName = symbol.Name,
                FullyQualifiedName = GetFullyQualifiedName(symbol)
            };

            // Check for DI patterns in symbol declaration
            var symbolSyntaxReferences = await FindSymbolSyntaxReferencesAsync(symbol, compilation, cancellationToken);

            foreach (var syntax in symbolSyntaxReferences)
            {
                if (syntax.SyntaxTree != null)
                {
                    var sourceText = await syntax.SyntaxTree.GetTextAsync(cancellationToken);
                    var sourceCode = sourceText.ToString();

                    // Check for DI patterns
                    usageInfo.HasInjectAttribute |= CheckInjectAttribute(sourceCode, syntax);
                    usageInfo.HasServiceRegistration |= CheckServiceRegistration(sourceCode, symbol);
                    usageInfo.HasConstructorInjection |= CheckConstructorInjection(sourceCode, syntax);
                    usageInfo.HasPropertyInjection |= CheckPropertyInjection(sourceCode, syntax);
                    usageInfo.HasMethodInjection |= CheckMethodInjection(sourceCode, syntax);
                }
            }

            if (usageInfo.HasAnyDIUsage)
            {
                usageInfo.Confidence = CalculateDIConfidence(usageInfo);
                _logger.LogDebug(
                    "Detected dependency injection usage for {SymbolName} with confidence {Confidence}",
                    symbol.Name,
                    usageInfo.Confidence);
            }

            return usageInfo.HasAnyDIUsage ? usageInfo : null;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error detecting DI usage for symbol: {SymbolName}", symbol.Name);
            return null;
        }
    }

    /// <summary>
    /// Detects serialization usage for a symbol.
    /// </summary>
    /// <param name="symbol">The symbol to check.</param>
    /// <param name="compilation">The compilation containing the symbol.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the detection operation and contains serialization usage info.</returns>
    public async Task<SerializationUsageInfo?> DetectSerializationUsageAsync(
        ISymbol symbol,
        Compilation compilation,
        CancellationToken cancellationToken = default)
    {
        if (symbol == null || compilation == null)
        {
            return null;
        }

        try
        {
            _logger.LogDebug("Checking serialization usage for symbol: {SymbolName}", symbol.Name);

            var usageInfo = new SerializationUsageInfo
            {
                SymbolName = symbol.Name,
                FullyQualifiedName = GetFullyQualifiedName(symbol)
            };

            // Check for serialization patterns in symbol declaration and attributes
            var symbolSyntaxReferences = await FindSymbolSyntaxReferencesAsync(symbol, compilation, cancellationToken);

            foreach (var syntax in symbolSyntaxReferences)
            {
                if (syntax.SyntaxTree != null)
                {
                    var sourceText = await syntax.SyntaxTree.GetTextAsync(cancellationToken);
                    var sourceCode = sourceText.ToString();

                    // Check for serialization patterns
                    usageInfo.HasSerializableAttribute |= CheckSerializableAttribute(sourceCode, syntax);
                    usageInfo.HasDataContractAttribute |= CheckDataContractAttribute(sourceCode, syntax);
                    usageInfo.HasJsonPropertyAttribute |= CheckJsonPropertyAttribute(sourceCode, syntax);
                    usageInfo.HasXmlSerializationAttribute |= CheckXmlSerializationAttribute(sourceCode, syntax);
                }
            }

            if (usageInfo.HasAnySerializationUsage)
            {
                usageInfo.Confidence = CalculateSerializationConfidence(usageInfo);
                _logger.LogDebug(
                    "Detected serialization usage for {SymbolName} with confidence {Confidence}",
                    symbol.Name,
                    usageInfo.Confidence);
            }

            return usageInfo.HasAnySerializationUsage ? usageInfo : null;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error detecting serialization usage for symbol: {SymbolName}", symbol.Name);
            return null;
        }
    }

    /// <summary>
    /// Gets the overall dynamic access confidence for a symbol.
    /// </summary>
    /// <param name="symbol">The symbol to evaluate.</param>
    /// <param name="reflectionInfo">Reflection usage information.</param>
    /// <param name="diInfo">Dependency injection usage information.</param>
    /// <param name="serializationInfo">Serialization usage information.</param>
    /// <returns>The overall confidence level.</returns>
    public ConfidenceLevel GetOverallDynamicAccessConfidence(
        ISymbol symbol,
        ReflectionUsageInfo? reflectionInfo,
        DependencyInjectionUsageInfo? diInfo,
        SerializationUsageInfo? serializationInfo)
    {
        var confidences = new List<(ConfidenceLevel Confidence, double Weight)>();

        if (reflectionInfo?.HasAnyReflectionUsage == true)
        {
            confidences.Add((reflectionInfo.Confidence, 0.4)); // 40% weight
        }

        if (diInfo?.HasAnyDIUsage == true)
        {
            confidences.Add((diInfo.Confidence, 0.4)); // 40% weight
        }

        if (serializationInfo?.HasAnySerializationUsage == true)
        {
            confidences.Add((serializationInfo.Confidence, 0.2)); // 20% weight
        }

        if (!confidences.Any())
        {
            return ConfidenceLevel.High; // No dynamic access detected
        }

        // Calculate weighted average confidence
        var weightedSum = confidences.Sum(c => (int)c.Confidence * c.Weight);
        var totalWeight = confidences.Sum(c => c.Weight);
        var averageConfidence = weightedSum / totalWeight;

        return averageConfidence switch
        {
            >= 2.5 => ConfidenceLevel.High,
            >= 1.5 => ConfidenceLevel.Medium,
            _ => ConfidenceLevel.Low
        };
    }

    /// <summary>
    /// Finds syntax references for a symbol.
    /// </summary>
    /// <param name="symbol">The symbol to find references for.</param>
    /// <param name="compilation">The compilation containing the symbol.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the search operation and contains syntax references.</returns>
    private async Task<List<SyntaxNode>> FindSymbolSyntaxReferencesAsync(
        ISymbol symbol,
        Compilation compilation,
        CancellationToken cancellationToken)
    {
        var syntaxNodes = new List<SyntaxNode>();

        // Get symbol locations
        foreach (var location in symbol.Locations)
        {
            if (location.IsInSource)
            {
                var syntaxTree = compilation.SyntaxTrees.FirstOrDefault(t => t.FilePath == location.SourceTree?.FilePath);
                if (syntaxTree != null)
                {
                    var root = await syntaxTree.GetRootAsync(cancellationToken);
                    var syntaxNode = root.FindNode(location.SourceSpan);
                    if (syntaxNode != null)
                    {
                        syntaxNodes.Add(syntaxNode);
                    }
                }
            }
        }

        return syntaxNodes;
    }

    /// <summary>
    /// Gets the fully qualified name for a symbol.
    /// </summary>
    /// <param name="symbol">The symbol to get the name for.</param>
    /// <returns>The fully qualified name.</returns>
    private static string GetFullyQualifiedName(ISymbol symbol)
    {
        return symbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
    }

    /// <summary>
    /// Initializes dynamic access detection patterns.
    /// </summary>
    private void InitializePatterns()
    {
        // Reflection patterns
        _reflectionPatterns = new[]
        {
            new Regex(@"GetType\s*\("),
            new Regex(@"GetMethod\s*\("),
            new Regex(@"GetProperty\s*\("),
            new Regex(@"GetField\s*\("),
            new Regex(@"InvokeMember\s*\("),
            new Regex(@"Activator\.CreateInstance"),
            new Regex(@"Assembly\.Load"),
            new Regex(@"Assembly\.LoadFrom"),
            new Regex(@"CreateInstance"),
            new Regex(@"\.Invoke")
        };

        // Dependency injection patterns
        _dependencyInjectionPatterns = new[]
        {
            new Regex(@"\[Inject\]"),
            new Regex(@"\[FromServices\]"),
            new Regex(@"services\.AddTransient"),
            new Regex(@"services\.AddScoped"),
            new Regex(@"services\.AddSingleton"),
            new Regex(@"RegisterType"),
            new Regex(@"ComponentFactory"),
            new Regex(@"ServiceProvider"),
            new Regex(@"IServiceProvider")
        };

        // Serialization patterns
        _serializationPatterns = new[]
        {
            new Regex(@"\[Serializable\]"),
            new Regex(@"\[DataContract\]"),
            new Regex(@"\[DataMember\]"),
            new Regex(@"\[JsonProperty\]"),
            new Regex(@"\[XmlAttribute\]"),
            new Regex(@"\[XmlIgnore\]"),
            new Regex(@"ISerializable"),
            new Regex(@"JsonSerializer"),
            new Regex(@"XmlSerializer"),
            new Regex(@"BinaryFormatter")
        };
    }

    // Pattern checking methods
    private bool CheckReflectionPatterns(string sourceCode, ISymbol symbol)
    {
        var symbolName = symbol.Name;
        return _reflectionPatterns.Any(pattern =>
            pattern.IsMatch(sourceCode) &&
            sourceCode.Contains(symbolName));
    }

    private bool CheckStringBasedAccess(string sourceCode, ISymbol symbol)
    {
        var symbolName = symbol.Name;
        return sourceCode.Contains($"\"{symbolName}\"") ||
               sourceCode.Contains($"'{symbolName}'") ||
               sourceCode.Contains($"{symbolName}.GetType()");
    }

    private bool CheckTypeBasedAccess(string sourceCode, ISymbol symbol)
    {
        var typeName = GetFullyQualifiedName(symbol);
        return sourceCode.Contains($"typeof({symbol.Name})") ||
               sourceCode.Contains($"typeof({typeName})");
    }

    private bool CheckReflectionAttributes(ISymbol symbol)
    {
        return symbol.GetAttributes().Any(attr =>
            attr.AttributeClass?.Name.Contains("Reflection") == true ||
            attr.AttributeClass?.Name.Contains("Dynamic") == true);
    }

    private bool CheckInjectAttribute(string sourceCode, SyntaxNode syntax)
    {
        return sourceCode.Contains("[Inject]") ||
               sourceCode.Contains("[FromServices]") ||
               sourceCode.Contains("[Import]");
    }

    private bool CheckServiceRegistration(string sourceCode, ISymbol symbol)
    {
        return _dependencyInjectionPatterns.Any(pattern =>
            pattern.IsMatch(sourceCode) &&
            sourceCode.Contains(symbol.Name));
    }

    private bool CheckConstructorInjection(string sourceCode, SyntaxNode syntax)
    {
        return syntax is ConstructorDeclarationSyntax &&
               _dependencyInjectionPatterns.Any(pattern => pattern.IsMatch(sourceCode));
    }

    private bool CheckPropertyInjection(string sourceCode, SyntaxNode syntax)
    {
        return syntax is PropertyDeclarationSyntax &&
               sourceCode.Contains("[Inject]") ||
               sourceCode.Contains("[FromServices]");
    }

    private bool CheckMethodInjection(string sourceCode, SyntaxNode syntax)
    {
        return syntax is MethodDeclarationSyntax &&
               sourceCode.Contains("[FromServices]");
    }

    private bool CheckSerializableAttribute(string sourceCode, SyntaxNode syntax)
    {
        return sourceCode.Contains("[Serializable]") ||
               syntax.HasTrailingTrivia || syntax.GetLeadingTrivia().Any(t => t.ToString().Contains("[Serializable]"));
    }

    private bool CheckDataContractAttribute(string sourceCode, SyntaxNode syntax)
    {
        return sourceCode.Contains("[DataContract]") ||
               sourceCode.Contains("[DataMember]");
    }

    private bool CheckJsonPropertyAttribute(string sourceCode, SyntaxNode syntax)
    {
        return sourceCode.Contains("[JsonProperty]") ||
               sourceCode.Contains("[JsonIgnore]") ||
               sourceCode.Contains("[JsonPropertyName]");
    }

    private bool CheckXmlSerializationAttribute(string sourceCode, SyntaxNode syntax)
    {
        return sourceCode.Contains("[XmlAttribute]") ||
               sourceCode.Contains("[XmlElement]") ||
               sourceCode.Contains("[XmlIgnore]");
    }

    private static ConfidenceLevel CalculateReflectionConfidence(ReflectionUsageInfo info)
    {
        var indicators = 0;
        if (info.HasReflectionUsage) indicators++;
        if (info.HasStringBasedAccess) indicators++;
        if (info.HasTypeBasedAccess) indicators++;
        if (info.HasReflectionAttributes) indicators++;

        return indicators switch
        {
            >= 3 => ConfidenceLevel.High,
            >= 2 => ConfidenceLevel.Medium,
            _ => ConfidenceLevel.Low
        };
    }

    private static ConfidenceLevel CalculateDIConfidence(DependencyInjectionUsageInfo info)
    {
        var indicators = 0;
        if (info.HasInjectAttribute) indicators++;
        if (info.HasServiceRegistration) indicators++;
        if (info.HasConstructorInjection) indicators++;
        if (info.HasPropertyInjection) indicators++;
        if (info.HasMethodInjection) indicators++;

        return indicators switch
        {
            >= 3 => ConfidenceLevel.High,
            >= 2 => ConfidenceLevel.Medium,
            _ => ConfidenceLevel.Low
        };
    }

    private static ConfidenceLevel CalculateSerializationConfidence(SerializationUsageInfo info)
    {
        var indicators = 0;
        if (info.HasSerializableAttribute) indicators++;
        if (info.HasDataContractAttribute) indicators++;
        if (info.HasJsonPropertyAttribute) indicators++;
        if (info.HasXmlSerializationAttribute) indicators++;

        return indicators switch
        {
            >= 2 => ConfidenceLevel.High,
            >= 1 => ConfidenceLevel.Medium,
            _ => ConfidenceLevel.Low
        };
    }
}

/// <summary>
/// Interface for detecting dynamic code access patterns.
/// </summary>
public interface IDynamicAccessDetector
{
    /// <summary>
    /// Detects reflection usage for a symbol.
    /// </summary>
    /// <param name="symbol">The symbol to check.</param>
    /// <param name="compilation">The compilation containing the symbol.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the detection operation and contains reflection usage info.</returns>
    Task<ReflectionUsageInfo?> DetectReflectionUsageAsync(ISymbol symbol, Compilation compilation, CancellationToken cancellationToken = default);

    /// <summary>
    /// Detects dependency injection usage for a symbol.
    /// </summary>
    /// <param name="symbol">The symbol to check.</param>
    /// <param name="compilation">The compilation containing the symbol.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the detection operation and contains DI usage info.</returns>
    Task<DependencyInjectionUsageInfo?> DetectDependencyInjectionUsageAsync(ISymbol symbol, Compilation compilation, CancellationToken cancellationToken = default);

    /// <summary>
    /// Detects serialization usage for a symbol.
    /// </summary>
    /// <param name="symbol">The symbol to check.</param>
    /// <param name="compilation">The compilation containing the symbol.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the detection operation and contains serialization usage info.</returns>
    Task<SerializationUsageInfo?> DetectSerializationUsageAsync(ISymbol symbol, Compilation compilation, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the overall dynamic access confidence for a symbol.
    /// </summary>
    /// <param name="symbol">The symbol to evaluate.</param>
    /// <param name="reflectionInfo">Reflection usage information.</param>
    /// <param name="diInfo">Dependency injection usage information.</param>
    /// <param name="serializationInfo">Serialization usage information.</param>
    /// <returns>The overall confidence level.</returns>
    ConfidenceLevel GetOverallDynamicAccessConfidence(
        ISymbol symbol,
        ReflectionUsageInfo? reflectionInfo,
        DependencyInjectionUsageInfo? diInfo,
        SerializationUsageInfo? serializationInfo);
}

/// <summary>
/// Information about reflection usage for a symbol.
/// </summary>
public class ReflectionUsageInfo
{
    public string SymbolName { get; set; } = string.Empty;
    public string FullyQualifiedName { get; set; } = string.Empty;
    public bool HasReflectionUsage { get; set; }
    public bool HasStringBasedAccess { get; set; }
    public bool HasTypeBasedAccess { get; set; }
    public bool HasReflectionAttributes { get; set; }
    public bool HasAnyReflectionUsage => HasReflectionUsage || HasStringBasedAccess || HasTypeBasedAccess || HasReflectionAttributes;
    public ConfidenceLevel Confidence { get; set; }
    public Dictionary<string, object> Metadata { get; set; } = new();
}

/// <summary>
/// Information about dependency injection usage for a symbol.
/// </summary>
public class DependencyInjectionUsageInfo
{
    public string SymbolName { get; set; } = string.Empty;
    public string FullyQualifiedName { get; set; } = string.Empty;
    public bool HasInjectAttribute { get; set; }
    public bool HasServiceRegistration { get; set; }
    public bool HasConstructorInjection { get; set; }
    public bool HasPropertyInjection { get; set; }
    public bool HasMethodInjection { get; set; }
    public bool HasAnyDIUsage => HasInjectAttribute || HasServiceRegistration || HasConstructorInjection || HasPropertyInjection || HasMethodInjection;
    public ConfidenceLevel Confidence { get; set; }
    public Dictionary<string, object> Metadata { get; set; } = new();
}

/// <summary>
/// Information about serialization usage for a symbol.
/// </summary>
public class SerializationUsageInfo
{
    public string SymbolName { get; set; } = string.Empty;
    public string FullyQualifiedName { get; set; } = string.Empty;
    public bool HasSerializableAttribute { get; set; }
    public bool HasDataContractAttribute { get; set; }
    public bool HasJsonPropertyAttribute { get; set; }
    public bool HasXmlSerializationAttribute { get; set; }
    public bool HasAnySerializationUsage => HasSerializableAttribute || HasDataContractAttribute || HasJsonPropertyAttribute || HasXmlSerializationAttribute;
    public ConfidenceLevel Confidence { get; set; }
    public Dictionary<string, object> Metadata { get; set; } = new();
}