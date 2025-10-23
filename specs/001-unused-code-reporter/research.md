# Research Findings: Unused Code & File Reporter

**Date**: 2025-10-23
**Purpose**: Technical research and decision documentation for implementation planning

## Key Technical Decisions

### 1. Analysis Engine Approach

**Decision**: Use **MSBuildWorkspace** instead of Roslyn Analyzer for solution-wide analysis.

**Rationale**:
- MSBuildWorkspace provides complete solution context with all project references and MSBuild properties
- Enables accurate cross-project analysis essential for determining truly unused code
- Handles different build configurations and target frameworks properly
- Automatically resolves NuGet package references and dependencies

**Alternatives Considered**:
- Roslyn Analyzer: Rejected due to per-project scope limitations and limited cross-project visibility
- Custom AST parsing: Rejected due to complexity and lack of semantic understanding

### 2. Symbol Reference Analysis Performance

**Decision**: Implement multi-level symbol tracking with efficient reference location discovery.

**Rationale**:
- Use semantic model analysis to find all symbol references across the solution
- Implement batch processing to handle large solutions without memory exhaustion
- Cache reference locations to avoid redundant processing

**Key Patterns**:
```csharp
// Efficient symbol discovery using semantic models
var symbolReferences = compilation.SyntaxTrees
    .SelectMany(tree => tree.GetRoot().DescendantNodes())
    .Where(n => n is IdentifierNameSyntax or GenericNameSyntax)
    .Select(node => semanticModel.GetSymbolInfo(node).Symbol)
    .Where(symbol => symbol != null && !symbol.IsImplicitlyDeclared);
```

### 3. False Positive Mitigation Strategy

**Decision**: Implement comprehensive detection patterns for dynamic code access.

**Rationale**: Minimize false positives while maintaining safety and accuracy as required by constitution.

**Detection Patterns**:
- **Reflection Detection**: Identify `GetType().GetMethod()`, `Activator.CreateInstance`, and string-based symbol references
- **Dependency Injection Detection**: Recognize `[Inject]`, `[FromServices]` attributes and DI container registration patterns
- **Serialization Detection**: Detect `[JsonSerializable]`, `[DataContract]`, `[Serializable]` attributes
- **Configuration Patterns**: Handle app settings binding and configuration reflection patterns

### 4. Performance Optimization Strategy

**Decision**: Implement multi-tier caching and parallel processing with memory management.

**Rationale**: Meet performance targets for large solutions (100+ projects, 100K+ files).

**Caching Strategy**:
1. **In-Memory Cache**: Session-level caching for repeated analyses
2. **Persistent Cache**: Disk-based cache with invalidation based on file modification times
3. **Incremental Analysis**: Process only changed files and their dependencies

**Parallel Processing**:
- Use MSBuildWorkspace instances with semaphore-based concurrency control
- Process projects in parallel within the same workspace (safe pattern)
- Implement batch processing for symbol analysis with memory management

### 5. Cross-Platform Distribution

**Decision**: Publish as .NET 8 self-contained CLI tool with NuGet package distribution.

**Rationale**:
- Self-contained deployment eliminates .NET SDK dependencies for end users
- NuGet distribution enables `dotnet tool install` integration
- Cross-platform compatibility through .NET's platform abstraction

**Technical Approach**:
- Target .NET 8 with Native AOT support for faster startup
- Use System.CommandLine for CLI argument parsing
- Implement platform-agnostic file path handling
- Create NuGet package with tool manifest

### 6. Configuration System

**Decision**: Implement `.unusedignore` file with pattern-based exclusions.

**Rationale**: Provide developer control and reduce false positives as required by constitution.

**Configuration Categories**:
- **File Patterns**: Glob patterns for excluding files and directories
- **Symbol Patterns**: Regex patterns for excluding specific symbol names
- **Project Patterns**: Patterns for excluding entire projects
- **Reflection Patterns**: Custom reflection usage patterns to respect

### 7. Testing Strategy

**Decision**: Comprehensive testing with real .NET solutions of varying complexity.

**Rationale**: Ensure accuracy and reliability across different solution structures.

**Testing Approach**:
- **Unit Tests**: Individual component testing with mocked Roslyn workspaces
- **Integration Tests**: Real solution analysis with known expected results
- **Performance Tests**: Benchmark against large enterprise solutions
- **Cross-Platform Tests**: Validation on Windows, macOS, and Linux

## Architecture Recommendations

### Core Components

1. **Solution Loader**: MSBuildWorkspace-based solution loading with error handling
2. **Symbol Analyzer**: Comprehensive symbol usage analysis with reference tracking
3. **File Scanner**: Source file analysis and dependency mapping
4. **Ignore Rules Engine**: Pattern matching and exclusion logic
5. **Reporting Engine**: Multi-format output generation (Console, JSON, CSV)
6. **Cache Manager**: Multi-level caching for performance optimization

### Project Structure

```
UnusedCodeAnalyzer/
├── src/
│   ├── UnusedCodeAnalyzer.Core/           # Analysis engine
│   │   ├── Models/                         # Data models
│   │   ├── Services/                       # Core analysis services
│   │   └── Utils/                          # Utilities and helpers
│   ├── UnusedCodeAnalyzer.CLI/             # Command line interface
│   │   ├── Commands/                       # CLI command handlers
│   │   ├── Options/                        # Command line options
│   │   └── Services/                       # CLI-specific services
│   └── UnusedCodeAnalyzer.Common/          # Shared utilities
├── tests/
│   ├── UnusedCodeAnalyzer.Core.Tests/      # Core component tests
│   ├── UnusedCodeAnalyzer.CLI.Tests/       # CLI integration tests
│   └── UnusedCodeAnalyzer.Performance.Tests/ # Performance benchmarks
├── samples/                                # Sample solutions for testing
└── docs/                                   # Documentation
```

### Performance Targets

- **Medium Solutions** (10-50 projects): Under 5 minutes analysis time
- **Large Solutions** (100+ projects): Under 30 minutes analysis time
- **Memory Usage**: Under 2GB for large solutions with proper memory management
- **Startup Time**: Under 2 seconds with Native AOT compilation

## Technology Stack

### Core Technologies
- **.NET 8**: Latest framework with performance improvements and cross-platform support
- **Microsoft.CodeAnalysis**: Roslyn APIs for code analysis and symbol discovery
- **Microsoft.Build**: MSBuild APIs for workspace management
- **System.CommandLine**: Modern CLI argument parsing and help generation
- **System.Text.Json**: High-performance JSON serialization
- **CsvHelper**: CSV output generation

### Testing & Quality
- **xUnit**: Modern testing framework with parallel test execution
- **Moq**: Mocking framework for unit testing
- **FluentAssertions**: Readable assertion syntax
- **BenchmarkDotNet**: Performance benchmarking

### Distribution & Packaging
- **NuGet**: Package distribution and versioning
- **dotnet tool**: CLI tool installation and management
- **GitHub Actions**: CI/CD pipeline for automated builds and releases

## Implementation Phases

### Phase 1: Core Analysis Engine
- MSBuildWorkspace integration
- Basic symbol analysis
- Console output
- Simple configuration support

### Phase 2: Advanced Features
- JSON and CSV output formats
- Comprehensive ignore rules
- Performance optimizations
- Cross-platform validation

### Phase 3: Production Readiness
- Comprehensive testing suite
- Documentation and examples
- NuGet package distribution
- CI/CD integration

This research provides a solid technical foundation for implementing a robust, performant, and user-friendly CLI tool that meets all constitutional requirements for safety, accuracy, and developer control.