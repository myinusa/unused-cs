# Architecture Documentation

## Overview

The Unused Code & File Reporter follows clean architecture principles with a modular, extensible design that separates concerns and enables easy testing and maintenance.

## System Architecture

```mermaid
graph TB
    CLI[CLI Layer] --> Core[Core Analysis Engine]
    CLI --> Common[Common Utilities]

    Core --> Analysis[Analysis Services]
    Core --> Configuration[Configuration Services]
    Core --> Reporting[Reporting Services]
    Core --> Caching[Caching Services]

    Analysis --> Solution[Solution Analyzer]
    Analysis --> Project[Project Analyzer]
    Analysis --> Symbol[Symbol Analyzer]
    Analysis --> File[File Analyzer]

    Configuration --> ConfigLoader[Configuration Loader]
    Configuration --> IgnoreRules[Ignore Rules Engine]
    Configuration --> Validation[Configuration Validator]

    Reporting --> Console[Console Reporter]
    Reporting --> Progress[Progress Reporter]
    Reporting --> Generators[Report Generators]

    Caching --> CacheManager[Cache Manager]
    Caching --> ReferenceCache[Reference Cache]
```

## Core Components

### 1. CLI Layer (`UnusedCodeAnalyzer.CLI`)

**Purpose**: Command-line interface and user interaction

**Key Components**:
- **Commands**: CLI command handlers (`AnalyzeCommand`)
- **Options**: Command-line argument parsing (`AnalyzeOptions`)
- **Services**: CLI-specific services (`ProgressReporter`, `ConfigurationValidator`)
- **Dependency Injection**: Service configuration and registration

**Responsibilities**:
- Parse command-line arguments
- Coordinate analysis workflow
- Handle user interaction and progress reporting
- Manage configuration validation

### 2. Core Analysis Engine (`UnusedCodeAnalyzer.Core`)

**Purpose**: Core analysis logic and business rules

**Key Components**:
- **Analysis Services**: Solution, project, symbol, and file analysis
- **Configuration Management**: Loading and validation of analysis settings
- **Reporting Engine**: Multiple format report generation
- **Caching System**: Performance optimization through intelligent caching

**Key Interfaces**:
- `ISolutionAnalyzer`: Main analysis orchestrator
- `IProjectAnalyzer`: Individual project analysis
- `ISymbolAnalyzer`: Symbol usage analysis
- `IFileAnalyzer`: File-level analysis
- `IConsoleReporter`: Progress and result reporting

### 3. Common Utilities (`UnusedCodeAnalyzer.Common`)

**Purpose**: Shared utilities and cross-cutting concerns

**Key Components**:
- **Logging**: Structured logging with performance monitoring
- **Validation**: Comprehensive validation framework
- **Error Handling**: User-friendly error messages and recovery
- **Models**: Shared data models and enums

## Data Flow

### Analysis Workflow

1. **Initialization**
   ```mermaid
   sequenceDiagram
       participant CLI
       participant Config as Configuration
       participant Solution as SolutionAnalyzer
       participant Cache as CacheManager

       CLI->>Config: Load configuration
       CLI->>Cache: Initialize cache
       CLI->>Solution: Start analysis
   ```

2. **Solution Loading**
   ```mermaid
   sequenceDiagram
       participant Solution as SolutionAnalyzer
       participant MSBuild as MSBuildWorkspace
       participant Project as ProjectAnalyzer
       participant Cache as CacheManager

       Solution->>MSBuild: Open solution
       MSBuild->>Solution: Return projects
       loop For each project
           Solution->>Cache: Check cache
           alt Cache miss
               Solution->>Project: Analyze project
               Project->>Cache: Store results
           end
       end
   ```

3. **Symbol Analysis**
   ```mermaid
   sequenceDiagram
       participant Symbol as SymbolAnalyzer
       participant Semantic as SemanticAnalyzer
       participant Dynamic as DynamicAccessDetector
       participant Cache as ReferenceCache

       Symbol->>Semantic: Get semantic model
       Semantic->>Symbol: Return symbols
       loop For each symbol
           Symbol->>Cache: Find references
           alt No references found
               Symbol->>Dynamic: Check dynamic access
               Dynamic->>Symbol: Return usage patterns
           end
       end
   ```

## Design Patterns

### 1. Repository Pattern
- **Implementation**: `IReferenceCache`, `ICacheManager`
- **Purpose**: Abstract data storage and retrieval
- **Benefits**: Testability, flexibility in storage implementation

### 2. Strategy Pattern
- **Implementation**: `IRecoveryStrategy`, `IReportGenerator`
- **Purpose**: Pluggable algorithms for different scenarios
- **Benefits**: Extensibility, maintainability

### 3. Factory Pattern
- **Implementation**: Service registration and DI container
- **Purpose**: Create and configure service instances
- **Benefits**: Loose coupling, configuration flexibility

### 4. Observer Pattern
- **Implementation**: Progress reporting and event handling
- **Purpose**: Notify interested parties of analysis progress
- **Benefits**: Decoupled progress tracking

## Key Design Decisions

### 1. MSBuildWorkspace Integration
**Decision**: Use MSBuildWorkspace instead of direct file parsing

**Rationale**:
- Provides complete solution context
- Handles complex project references and dependencies
- Supports all .NET project types
- Maintains accuracy in symbol resolution

### 2. Multi-Level Caching
**Decision**: Implement both memory and persistent caching

**Rationale**:
- Memory cache for fast access to frequently used data
- Persistent cache for durability across sessions
- Improves performance for large solutions
- Enables incremental analysis

### 3. Conservative Analysis with Confidence Levels
**Decision**: Provide confidence levels for unused code detection

**Rationale**:
- Minimizes false positives
- Helps developers make informed decisions
- Accounts for dynamic code patterns
- Maintains safety-first approach

### 4. Extensible Configuration System
**Decision**: Support multiple configuration sources and formats

**Rationale**:
- Flexibility for different use cases
- Support for team-specific configurations
- Easy integration with existing workflows
- Future extensibility

## Performance Considerations

### 1. Parallel Processing
- **Project-level parallelism**: Analyze multiple projects simultaneously
- **Symbol-level parallelism**: Process symbols within projects concurrently
- **Semaphore-based limiting**: Prevent resource exhaustion

### 2. Memory Management
- **Batch processing**: Process large solutions in chunks
- **Lazy loading**: Load data only when needed
- **Disposable patterns**: Proper cleanup of resources

### 3. Caching Strategy
- **Smart invalidation**: Cache only when beneficial
- **Size limits**: Prevent memory bloat
- **Performance monitoring**: Track cache effectiveness

## Security Considerations

### 1. Read-Only Operation
- **Never modifies source code**
- **Safe by default**
- **Clear user communication**

### 2. File Access Validation
- **Path traversal protection**
- **Permission checking**
- **Input sanitization**

### 3. Error Handling
- **User-friendly messages**
- **No sensitive information leakage**
- **Graceful degradation**

## Testing Strategy

### 1. Unit Testing
- **Component isolation**: Mock external dependencies
- **Coverage requirements**: All public APIs tested
- **Edge case handling**: Boundary conditions and error cases

### 2. Integration Testing
- **Real solutions**: Test against actual .NET solutions
- **Cross-platform validation**: Windows, macOS, Linux
- **Performance testing**: Large solution analysis

### 3. End-to-End Testing
- **CLI workflow**: Complete command execution
- **Report generation**: All output formats
- **Configuration validation**: Various configuration scenarios

## Extensibility Points

### 1. Custom Analyzers
```csharp
public interface ICustomAnalyzer
{
    Task<AnalysisResult> AnalyzeAsync(Project project, AnalysisConfiguration config);
}
```

### 2. Report Generators
```csharp
public interface IReportGenerator
{
    Task GenerateReportAsync(SolutionAnalysis analysis, Stream output);
}
```

### 3. Validation Rules
```csharp
public interface IValidationRule<T>
{
    ValidationResult Validate(T item);
}
```

### 4. Recovery Strategies
```csharp
public interface IRecoveryStrategy
{
    Task<RecoveryResult> TryRecoverAsync(Exception exception, RecoveryContext context);
}
```

## Technology Stack

- **.NET 8**: Latest framework with performance improvements
- **C# 12**: Modern language features
- **Microsoft.CodeAnalysis**: Roslyn APIs for code analysis
- **Microsoft.Build**: MSBuild integration
- **System.CommandLine**: Modern CLI argument parsing
- **System.Text.Json**: High-performance JSON processing
- **xUnit**: Testing framework
- **Microsoft.Extensions.Logging**: Structured logging

## Future Architecture Considerations

### 1. Language Support
- **VB.NET**: Extend analysis to Visual Basic projects
- **F#: Add support for F# projects
- **Multi-language**: Handle mixed-language solutions

### 2. IDE Integration
- **VS Code Extension**: Editor integration
- **Visual Studio Extension**: Full IDE integration
- **Rider Plugin**: JetBrains IDE support

### 3. Cloud Integration
- **Azure DevOps**: Pipeline integration
- **GitHub Actions**: CI/CD integration
- **Web API**: REST API for programmatic access

### 4. Advanced Analysis
- **Code Metrics**: Cyclomatic complexity, maintainability index
- **Dependency Graph**: Visual representation of dependencies
- **Hotspot Analysis**: Identify areas requiring attention