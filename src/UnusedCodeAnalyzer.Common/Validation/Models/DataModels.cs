using System;
using System.Collections.Generic;

namespace UnusedCodeAnalyzer.Common.Validation.Models
{
    // Data Model Definitions based on data-model.md

    public class SolutionAnalysis
    {
        public string SolutionPath { get; set; } = string.Empty;
        public string SolutionName { get; set; } = string.Empty;
        public DateTime AnalysisTime { get; set; }
        public TimeSpan AnalysisDuration { get; set; }
        public AnalysisConfiguration Configuration { get; set; } = null!;
        public List<ProjectAnalysis> Projects { get; set; } = new();
        public AnalysisStatistics Statistics { get; set; } = null!;
        public List<AnalysisWarning> Warnings { get; set; } = new();
    }

    public class ProjectAnalysis
    {
        public string ProjectPath { get; set; } = string.Empty;
        public string ProjectName { get; set; } = string.Empty;
        public string TargetFramework { get; set; } = string.Empty;
        public List<SourceFileAnalysis> SourceFiles { get; set; } = new();
        public List<UnusedSymbol> UnusedSymbols { get; set; } = new();
        public List<UnusedFile> UnusedFiles { get; set; } = new();
        public ProjectStatistics Statistics { get; set; } = null!;
        public List<string> ProjectReferences { get; set; } = new();
        public List<string> PackageReferences { get; set; } = new();
    }

    public class UnusedSymbol
    {
        public string SymbolName { get; set; } = string.Empty;
        public string FullyQualifiedName { get; set; } = string.Empty;
        public SymbolKind Kind { get; set; }
        public Accessibility Accessibility { get; set; }
        public string ContainingType { get; set; } = string.Empty;
        public string FilePath { get; set; } = string.Empty;
        public int LineNumber { get; set; }
        public int ColumnNumber { get; set; }
        public List<string> Attributes { get; set; } = new();
        public SymbolReason Reason { get; set; }
        public ConfidenceLevel Confidence { get; set; }
    }

    public class SourceFileAnalysis
    {
        public string FilePath { get; set; }
        public string RelativePath { get; set; }
        public int TotalSymbols { get; set; }
        public int UsedSymbols { get; set; }
        public int UnusedSymbols { get; set; }
        public List<UnusedSymbol> UnusedSymbolsList { get; set; }
        public bool IsCompletelyUnused { get; set; }
        public FileAnalysisStatus Status { get; set; }
        public List<string> Exclusions { get; set; }
    }

    public class UnusedFile
    {
        public string FilePath { get; set; }
        public string RelativePath { get; set; }
        public DateTime LastModified { get; set; }
        public long FileSize { get; set; }
        public int EstimatedLinesOfCode { get; set; }
        public FileCategory Category { get; set; }
        public ExclusionReason ExclusionReason { get; set; }
        public List<string> PotentialReferences { get; set; }
    }

    public class AnalysisConfiguration
    {
        public IgnoreConfiguration IgnoreRules { get; set; }
        public AnalysisOptions Options { get; set; }
        public OutputConfiguration Output { get; set; }
        public PerformanceConfiguration Performance { get; set; }
    }

    public class IgnoreConfiguration
    {
        public List<FilePattern> FilePatterns { get; set; }
        public List<SymbolPattern> SymbolPatterns { get; set; }
        public List<ProjectPattern> ProjectPatterns { get; set; }
        public List<ReflectionPattern> ReflectionPatterns { get; set; }
        public List<AttributePattern> AttributePatterns { get; set; }
    }

    public class FilePattern
    {
        public string Pattern { get; set; }
        public PatternType Type { get; set; }
        public bool Include { get; set; }
        public string Description { get; set; }
    }

    public class SymbolPattern
    {
        public string Pattern { get; set; }
        public PatternType Type { get; set; }
        public bool Include { get; set; }
        public string Description { get; set; }
    }

    public class ProjectPattern
    {
        public string Pattern { get; set; }
        public PatternType Type { get; set; }
        public bool Include { get; set; }
        public string Description { get; set; }
    }

    public class ReflectionPattern
    {
        public string Pattern { get; set; }
        public PatternType Type { get; set; }
        public bool Include { get; set; }
        public string Description { get; set; }
    }

    public class AttributePattern
    {
        public string Pattern { get; set; }
        public PatternType Type { get; set; }
        public bool Include { get; set; }
        public string Description { get; set; }
    }

    public class AnalysisStatistics
    {
        public int TotalProjects { get; set; }
        public int TotalFiles { get; set; }
        public int TotalSymbols { get; set; }
        public int UnusedFiles { get; set; }
        public int UnusedSymbols { get; set; }
        public int ExcludedFiles { get; set; }
        public int ExcludedSymbols { get; set; }
        public TimeSpan TotalAnalysisTime { get; set; }
        public Dictionary<string, TimeSpan> ProjectAnalysisTimes { get; set; }
        public PerformanceMetrics Performance { get; set; }
    }

    public class ProjectStatistics
    {
        public int TotalFiles { get; set; }
        public int TotalSymbols { get; set; }
        public int UnusedSymbols { get; set; }
        public TimeSpan AnalysisTime { get; set; }
    }

    public class PerformanceMetrics
    {
        public TimeSpan CompilationTime { get; set; }
        public TimeSpan AnalysisTime { get; set; }
        public TimeSpan ValidationTime { get; set; }
        public long MemoryUsage { get; set; }
        public int ProcessedFiles { get; set; }
        public int ProcessedSymbols { get; set; }
    }

    public class AnalysisOptions
    {
        public bool IncludePrivateSymbols { get; set; }
        public bool IncludeTestProjects { get; set; }
        public bool IncludeGeneratedCode { get; set; }
        public bool EnableReflectionAnalysis { get; set; }
        public int MaxAnalysisDepth { get; set; }
        public TimeSpan TimeoutPerProject { get; set; }
    }

    public class OutputConfiguration
    {
        public string OutputPath { get; set; }
        public OutputFormat Format { get; set; }
        public bool IncludeStatistics { get; set; }
        public bool IncludeSourceCode { get; set; }
        public CompressionLevel Compression { get; set; }
    }

    public class PerformanceConfiguration
    {
        public int MaxConcurrentProjects { get; set; }
        public int MaxConcurrentFiles { get; set; }
        public long MaxMemoryUsage { get; set; }
        public TimeSpan CacheTimeout { get; set; }
        public bool EnableParallelProcessing { get; set; }
    }

    public class AnalysisWarning
    {
        public string Code { get; set; }
        public string Message { get; set; }
        public WarningSeverity Severity { get; set; }
        public string FilePath { get; set; }
        public string ProjectName { get; set; }
        public Dictionary<string, object> Context { get; set; }
    }

    // Enums
    public enum SymbolKind
    {
        Class,
        Interface,
        Struct,
        Enum,
        Method,
        Property,
        Field,
        Event,
        Delegate,
        Constructor,
        Destructor
    }

    public enum Accessibility
    {
        Public,
        Internal,
        Protected,
        Private,
        ProtectedInternal,
        PrivateProtected
    }

    public enum SymbolReason
    {
        NoReferences,
        OnlyReflectionUsage,
        OnlyDependencyInjection,
        OnlyInTests,
        ConditionalCompilation,
        ExcludedByPattern,
        GeneratedCode
    }

    public enum ConfidenceLevel
    {
        High,
        Medium,
        Low
    }

    public enum FileAnalysisStatus
    {
        Analyzed,
        CompletelyUnused,
        PartiallyUsed,
        Excluded,
        Error,
        Skipped
    }

    public enum FileCategory
    {
        Code,
        Generated,
        Test,
        Configuration,
        Documentation,
        External
    }

    public enum ExclusionReason
    {
        NotExcluded,
        IgnorePattern,
        GeneratedCode,
        TestFile,
        ConfigurationFile,
        ExternalDependency,
        ManualExclusion
    }

    public enum PatternType
    {
        Glob,
        Regex,
        Exact
    }

    public enum WarningSeverity
    {
        Info,
        Warning,
        Error
    }

    public enum OutputFormat
    {
        Json,
        Xml,
        Html,
        Csv,
        Markdown
    }

    public enum CompressionLevel
    {
        None,
        Fast,
        Balanced,
        Maximum
    }
}