# Data Model: Unused Code & File Reporter

**Date**: 2025-10-23
**Purpose**: Define data entities, relationships, and validation rules for the analysis system

## Core Entities

### 1. Analysis Context

#### SolutionAnalysis
```csharp
public class SolutionAnalysis
{
    public string SolutionPath { get; set; }
    public string SolutionName { get; set; }
    public DateTime AnalysisTime { get; set; }
    public TimeSpan AnalysisDuration { get; set; }
    public AnalysisConfiguration Configuration { get; set; }
    public List<ProjectAnalysis> Projects { get; set; }
    public AnalysisStatistics Statistics { get; set; }
    public List<AnalysisWarning> Warnings { get; set; }

    // Validation Rules
    // - SolutionPath must exist and be a valid .sln file
    // - SolutionName must be non-empty
    // - Projects list must not be empty
    // - Configuration must be valid
}
```

#### ProjectAnalysis
```csharp
public class ProjectAnalysis
{
    public string ProjectPath { get; set; }
    public string ProjectName { get; set; }
    public string TargetFramework { get; set; }
    public List<SourceFileAnalysis> SourceFiles { get; set; }
    public List<UnusedSymbol> UnusedSymbols { get; set; }
    public List<UnusedFile> UnusedFiles { get; set; }
    public ProjectStatistics Statistics { get; set; }
    public List<string> ProjectReferences { get; set; }
    public List<string> PackageReferences { get; set; }

    // Validation Rules
    // - ProjectPath must exist and be a valid .csproj file
    // - ProjectName must be non-empty
    // - TargetFramework must be valid .NET framework identifier
    // - SourceFiles must not be empty for projects with .cs files
}
```

### 2. Code Elements

#### UnusedSymbol
```csharp
public class UnusedSymbol
{
    public string SymbolName { get; set; }
    public string FullyQualifiedName { get; set; }
    public SymbolKind Kind { get; set; } // Class, Method, Property, Field, etc.
    public Accessibility Accessibility { get; set; } // Public, Internal, Private, etc.
    public string ContainingType { get; set; }
    public string FilePath { get; set; }
    public int LineNumber { get; set; }
    public int ColumnNumber { get; set; }
    public List<string> Attributes { get; set; }
    public SymbolReason Reason { get; set; } // Why considered unused
    public ConfidenceLevel Confidence { get; set; } // High, Medium, Low

    // Validation Rules
    // - SymbolName must be non-empty
    // - FullyQualifiedName must be valid C# identifier format
    // - FilePath must exist within project
    // - LineNumber and ColumnNumber must be positive
    // - Kind must be valid SymbolKind enum value
}
```

#### SourceFileAnalysis
```csharp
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
    public List<string> Exclusions { get; set; } // Reasons for exclusion

    // Validation Rules
    // - FilePath must exist within project directory
    // - RelativePath must be relative to project root
    // - Symbol counts must be non-negative
    // - TotalSymbols >= UnusedSymbols + UsedSymbols
}
```

#### UnusedFile
```csharp
public class UnusedFile
{
    public string FilePath { get; set; }
    public string RelativePath { get; set; }
    public DateTime LastModified { get; set; }
    public long FileSize { get; set; }
    public int EstimatedLinesOfCode { get; set; }
    public FileCategory Category { get; set; } // Code, Generated, Test, Config
    public ExclusionReason ExclusionReason { get; set; }
    public List<string> PotentialReferences { get; set; }

    // Validation Rules
    // - FilePath must exist and be a .cs file
    // - LastModified must be valid timestamp
    // - FileSize must be positive
    // - EstimatedLinesOfCode must be non-negative
}
```

### 3. Configuration

#### AnalysisConfiguration
```csharp
public class AnalysisConfiguration
{
    public IgnoreConfiguration IgnoreRules { get; set; }
    public AnalysisOptions Options { get; set; }
    public OutputConfiguration Output { get; set; }
    public PerformanceConfiguration Performance { get; set; }

    // Validation Rules
    // - All nested configurations must be valid
    // - Options must not conflict with each other
}
```

#### IgnoreConfiguration
```csharp
public class IgnoreConfiguration
{
    public List<FilePattern> FilePatterns { get; set; }
    public List<SymbolPattern> SymbolPatterns { get; set; }
    public List<ProjectPattern> ProjectPatterns { get; set; }
    public List<ReflectionPattern> ReflectionPatterns { get; set; }
    public List<AttributePattern> AttributePatterns { get; set; }

    // Validation Rules
    // - Pattern lists must not contain duplicate patterns
    // - All patterns must be valid regex or glob patterns
    // - No conflicting patterns allowed
}
```

#### FilePattern
```csharp
public class FilePattern
{
    public string Pattern { get; set; }
    public PatternType Type { get; set; } // Glob, Regex, Exact
    public bool Include { get; set; } // true for include, false for exclude
    public string Description { get; set; }

    // Validation Rules
    // - Pattern must be non-empty and syntactically valid
    // - Description must be provided for complex patterns
}
```

### 4. Analysis State

#### AnalysisStatistics
```csharp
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

    // Validation Rules
    // - All counts must be non-negative
    // - UnusedFiles <= TotalFiles
    // - UnusedSymbols <= TotalSymbols
    // - ProjectAnalysisTimes must have entry for each project
}
```

#### AnalysisWarning
```csharp
public class AnalysisWarning
{
    public string Code { get; set; }
    public string Message { get; set; }
    public WarningSeverity Severity { get; set; }
    public string FilePath { get; set; }
    public string ProjectName { get; set; }
    public Dictionary<string, object> Context { get; set; }

    // Validation Rules
    // - Code must follow established warning code format
    // - Message must be non-empty and descriptive
    // - Severity must be valid WarningSeverity enum value
}
```

## Enums and Value Types

### SymbolKind
```csharp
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
```

### Accessibility
```csharp
public enum Accessibility
{
    Public,
    Internal,
    Protected,
    Private,
    ProtectedInternal,
    PrivateProtected
}
```

### SymbolReason
```csharp
public enum SymbolReason
{
    NoReferences,          // No direct references found
    OnlyReflectionUsage,   // Only referenced through reflection
    OnlyDependencyInjection, // Only used via DI container
    OnlyInTests,           // Only referenced in test projects
    ConditionalCompilation, // Only used in specific build configurations
    ExcludedByPattern,     // Excluded by ignore configuration
    GeneratedCode,          // Part of generated code
}
```

### ConfidenceLevel
```csharp
public enum ConfidenceLevel
{
    High,    // Definitely unused, no edge cases
    Medium,  // Likely unused, but may have dynamic usage
    Low,     // Possibly unused, needs manual verification
}
```

### FileAnalysisStatus
```csharp
public enum FileAnalysisStatus
{
    Analyzed,              // Successfully analyzed
    CompletelyUnused,      // No referenced symbols in file
    PartiallyUsed,         // Some symbols used, some unused
    Excluded,              // Excluded by ignore rules
    Error,                 // Analysis failed
    Skipped,               // Skipped for other reasons
}
```

### FileCategory
```csharp
public enum FileCategory
{
    Code,                  // Regular source code
    Generated,             // Auto-generated code
    Test,                  // Test files
    Configuration,         // Configuration and setup
    Documentation,         // Documentation files
    External,              // External/third-party code
}
```

### ExclusionReason
```csharp
public enum ExclusionReason
{
    NotExcluded,           // File is not excluded
    IgnorePattern,         // Matches ignore file pattern
    GeneratedCode,         // Identified as generated code
    TestFile,              // Identified as test file
    ConfigurationFile,      // Configuration-related file
    ExternalDependency,     // External/third-party code
    ManualExclusion,       // Manually excluded
}
```

## Entity Relationships

### Primary Relationships
```
SolutionAnalysis (1) ──→ (N) ProjectAnalysis
ProjectAnalysis (1) ────→ (N) SourceFileAnalysis
ProjectAnalysis (1) ────→ (N) UnusedSymbol
ProjectAnalysis (1) ────→ (N) UnusedFile
SourceFileAnalysis (1) ─→ (N) UnusedSymbol
```

### Configuration Relationships
```
AnalysisConfiguration (1) ──→ (1) IgnoreConfiguration
IgnoreConfiguration (1) ────→ (N) FilePattern
IgnoreConfiguration (1) ────→ (N) SymbolPattern
IgnoreConfiguration (1) ────→ (N) ProjectPattern
```

### State Relationships
```
SolutionAnalysis (1) ──→ (1) AnalysisStatistics
SolutionAnalysis (1) ──→ (N) AnalysisWarning
ProjectAnalysis (1) ────→ (1) ProjectStatistics
```

## Data Flow and State Transitions

### Analysis Process Flow
1. **Initialization**: Create SolutionAnalysis with configuration
2. **Solution Loading**: Load all projects, create ProjectAnalysis instances
3. **Symbol Analysis**: Analyze each project, populate UnusedSymbol collections
4. **File Analysis**: Analyze source files, create SourceFileAnalysis and UnusedFile instances
5. **Statistics Calculation**: Compute analysis statistics and performance metrics
6. **Validation**: Validate all entities and relationships
7. **Report Generation**: Output analysis results in requested format

### State Validation Rules
- All file paths must be absolute and exist
- Project relationships must be bidirectional and consistent
- Symbol counts must be accurate and non-negative
- Exclusion rules must be applied consistently
- Analysis times must be reasonable and logged

## Error Handling and Edge Cases

### Validation Errors
- Invalid file paths or non-existent files
- Corrupted or invalid project files
- Circular project references
- Missing or broken dependencies
- Invalid ignore patterns
- Insufficient permissions

### Edge Case Handling
- Empty solutions or projects
- Very large solutions (memory management)
- Solutions with mixed .NET versions
- Projects with generated code
- Solutions with reflection-heavy code
- Cross-platform path handling

This data model provides a comprehensive foundation for implementing the Unused Code & File Reporter while maintaining the constitutional principles of safety, accuracy, and developer control.