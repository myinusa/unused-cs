# Implementation Plan: Unused Code & File Reporter

**Branch**: `001-unused-code-reporter` | **Date**: 2025-10-23 | **Spec**: [spec.md](spec.md)
**Input**: Feature specification from `/specs/001-unused-code-reporter/spec.md`

**Note**: This template is filled in by the `/speckit.plan` command. See `.specify/templates/commands/plan.md` for the execution workflow.

## Summary

Build a cross-platform .NET 8 CLI tool that analyzes entire solutions to identify unused code and files while maintaining safety and accuracy. The tool uses MSBuildWorkspace and Roslyn APIs for comprehensive symbol analysis, supports configurable exclusions via `.unusedignore` files, and outputs results in console, JSON, and CSV formats. Architecture follows clean architecture principles with modular components for solution loading, symbol analysis, file scanning, ignore rules, and reporting.

## Technical Context

**Language/Version**: .NET 8 with C# 12
**Primary Dependencies**: Microsoft.CodeAnalysis, Microsoft.Build, System.CommandLine, System.Text.Json, CsvHelper
**Storage**: File-based analysis with optional disk caching for performance
**Testing**: xUnit with Moq and FluentAssertions for comprehensive testing
**Target Platform**: Cross-platform CLI (Windows, macOS, Linux) with .NET tool distribution
**Project Type**: Single cross-platform CLI application with modular architecture
**Performance Goals**: Analyze medium solutions (10-50 projects) in under 5 minutes, large solutions (100+ projects) in under 30 minutes
**Constraints**: <2GB memory usage for large solutions, <2s startup time with Native AOT, read-only operation (no file modifications)
**Scale/Scope**: Support solutions with 100+ projects and 100K+ source files

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

### ✅ Constitution Compliance - PASSED

**I. Report-Only Safety (NON-NEGOTIABLE)**
- ✅ **Design**: Read-only analysis with no file modification capabilities
- ✅ **Implementation**: MSBuildWorkspace analysis without source code changes
- ✅ **Future**: Architecture supports optional destructive features as strictly opt-in extensions

**II. Whole-Solution Analysis**
- ✅ **Scope**: MSBuildWorkspace loads complete solution with all projects and dependencies
- ✅ **Cross-Project**: Accurate resolution of references between projects
- ✅ **Integration**: NuGet package and project reference resolution included

**III. Accuracy with Transparency**
- ✅ **Traceability**: Each unused symbol includes project, file path, line number, and confidence level
- ✅ **Explainability**: Clear categorization of why symbols are considered unused
- ✅ **Context**: Comprehensive metadata for developer evaluation

**IV. Developer Control & Trust**
- ✅ **Exclusions**: `.unusedignore` file with flexible pattern-based exclusions
- ✅ **No Surprises**: Conservative analysis with confidence levels and detailed reasoning
- ✅ **Manual Review**: Low-confidence items flagged for manual verification

**V. Practical Extensibility**
- ✅ **Modularity**: Clean architecture with separate components for extensibility
- ✅ **Interface-Based**: All core services defined as interfaces for easy extension
- ✅ **Incremental**: Design supports future features without rewrites (CI integration, IDE plugins)

### Additional Constraints Compliance

- ✅ **Cross-Platform**: Windows, macOS, Linux support through .NET 8
- ✅ **.NET SDK Compatibility**: Supports SDK-style projects on .NET 6+
- ✅ **Performance**: Multi-level caching and parallel processing for <30s target on large solutions
- ✅ **Ignore System**: Comprehensive `.unusedignore` with file, symbol, and reflection patterns
- ✅ **False Positive Mitigation**: DI/Reflection detection with confidence levels

No constitutional violations identified. Ready to proceed with implementation.

## Project Structure

### Documentation (this feature)

```text
specs/[###-feature]/
├── plan.md              # This file (/speckit.plan command output)
├── research.md          # Phase 0 output (/speckit.plan command)
├── data-model.md        # Phase 1 output (/speckit.plan command)
├── quickstart.md        # Phase 1 output (/speckit.plan command)
├── contracts/           # Phase 1 output (/speckit.plan command)
└── tasks.md             # Phase 2 output (/speckit.tasks command - NOT created by /speckit.plan)
```

### Source Code (repository root)

```text
src/
├── UnusedCodeAnalyzer.Core/                 # Core analysis engine
│   ├── Models/                             # Data models and entities
│   │   ├── Analysis/                       # Analysis result models
│   │   ├── Configuration/                  # Configuration models
│   │   └── Reporting/                      # Report output models
│   ├── Services/                          # Core business logic
│   │   ├── Analysis/                       # Solution and project analysis
│   │   ├── Configuration/                  # Configuration loading and validation
│   │   ├── Reporting/                      # Report generation services
│   │   └── Caching/                        # Performance caching services
│   ├── Interfaces/                         # Service interfaces for DI
│   ├── Utils/                              # Utilities and helpers
│   └── Extensions/                         # Extension methods
├── UnusedCodeAnalyzer.CLI/                  # Command-line interface
│   ├── Commands/                           # CLI command handlers
│   ├── Options/                            # Command-line argument options
│   ├── Services/                           # CLI-specific services
│   └── DependencyInjection/               # DI configuration
└── UnusedCodeAnalyzer.Common/              # Shared utilities and constants

tests/
├── UnusedCodeAnalyzer.Core.Tests/          # Core component unit tests
│   ├── Analysis/                           # Analysis engine tests
│   ├── Configuration/                      # Configuration tests
│   ├── Reporting/                          # Report generation tests
│   └── Utils/                              # Utility tests
├── UnusedCodeAnalyzer.CLI.Tests/           # CLI integration tests
├── UnusedCodeAnalyzer.Performance.Tests/   # Performance benchmarks
└── UnusedCodeAnalyzer.Integration.Tests/   # End-to-end integration tests
    ├── TestSolutions/                      # Sample solutions for testing
    │   ├── SmallSolution/                  # 5-10 projects
    │   ├── MediumSolution/                 # 20-50 projects
    │   └── LargeSolution/                  # 100+ projects
    └── ExpectedResults/                    # Expected analysis results

samples/                                     # Sample .sln files for demonstration
├── WebApiExample/                          # Sample web API solution
├── LibraryExample/                         # Sample library solution
└── EnterpriseExample/                       # Sample enterprise solution

docs/                                        # Documentation
├── architecture/                           # Architecture diagrams and decisions
├── usage/                                   # Usage examples and guides
└── api/                                     # API documentation
```

**Structure Decision**: Clean architecture with separation between core analysis engine, CLI interface, and comprehensive testing. The modular structure supports extensibility and maintains testability while following .NET best practices for CLI applications.

## Complexity Tracking

> **Fill ONLY if Constitution Check has violations that must be justified**

| Violation | Why Needed | Simpler Alternative Rejected Because |
|-----------|------------|-------------------------------------|
| No constitutional violations identified | All requirements satisfied within standard architectural patterns | N/A |

The implementation follows established best practices and constitutional requirements without unnecessary complexity. All architectural decisions are justified by the technical requirements and performance goals while maintaining simplicity and maintainability.
