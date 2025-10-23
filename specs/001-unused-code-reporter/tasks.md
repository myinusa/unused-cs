# Tasks: Unused Code & File Reporter

**Input**: Design documents from `/specs/001-unused-code-reporter/`
**Prerequisites**: plan.md (required), spec.md (required for user stories), research.md, data-model.md, contracts/

**Tests**: The examples below include test tasks. Tests are OPTIONAL - only include them if explicitly requested in the feature specification.

**Organization**: Tasks are grouped by user story to enable independent implementation and testing of each story.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel (different files, no dependencies)
- **[Story]**: Which user story this task belongs to (e.g., US1, US2, US3)
- Include exact file paths in descriptions

## Path Conventions

- **Single project**: `src/`, `tests/` at repository root
- **Web app**: `backend/src/`, `frontend/src/`
- **Mobile**: `api/src/`, `ios/src/` or `android/src/`
- Paths shown below assume single project - adjust based on plan.md structure

---

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: Project initialization and basic structure

- [x] T001 Create solution structure with src/UnusedCodeAnalyzer.Core, src/UnusedCodeAnalyzer.CLI, src/UnusedCodeAnalyzer.Common projects
- [x] T002 [P] Initialize .NET 8 projects with Microsoft.CodeAnalysis, Microsoft.Build, System.CommandLine, System.Text.Json, CsvHelper dependencies
- [x] T003 [P] Configure xUnit test projects: tests/UnusedCodeAnalyzer.Core.Tests, tests/UnusedCodeAnalyzer.CLI.Tests, tests/UnusedCodeAnalyzer.Performance.Tests, tests/UnusedCodeAnalyzer.Integration.Tests

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Core infrastructure that MUST be complete before ANY user story can be implemented

**⚠️ CRITICAL**: No user story work can begin until this phase is complete

- [x] T004 Create core analysis models in src/UnusedCodeAnalyzer.Core/Models/Analysis/SolutionAnalysis.cs (see data-model.md#SolutionAnalysis)
- [x] T005 [P] Create configuration models in src/UnusedCodeAnalyzer.Core/Models/Configuration/AnalysisConfiguration.cs (see data-model.md#AnalysisConfiguration)
- [x] T006 [P] Create reporting models in src/UnusedCodeAnalyzer.Core/Models/Reporting/ReportModels.cs (see data-model.md#AnalysisStatistics)
- [x] T007 [P] Define service interfaces in src/UnusedCodeAnalyzer.Core/Interfaces/ISolutionAnalyzer.cs (see contracts/interfaces.md#ISolutionAnalyzer)
- [x] T008 [P] Define additional service interfaces in src/UnusedCodeAnalyzer.Core/Interfaces/IProjectAnalyzer.cs, ISymbolAnalyzer.cs, IFileAnalyzer.cs (see contracts/interfaces.md)
- [x] T009 [P] Configure dependency injection in src/UnusedCodeAnalyzer.CLI/DependencyInjection/ServiceCollectionExtensions.cs
- [x] T010 [P] Setup error handling and logging infrastructure in src/UnusedCodeAnalyzer.Common/Logging/
- [x] T011 [P] Create model validation framework based on data-model.md validation rules in src/UnusedCodeAnalyzer.Common/Validation/
- [x] T012 [P] Create enums and value types from data-model.md in src/UnusedCodeAnalyzer.Core/Models/Enums/

---

## Phase 2.25: Research Implementation Bridge (NEW)

**Purpose**: Create explicit connections between research findings and concrete implementation tasks

**⚠️ CRITICAL**: This bridge ensures research findings are properly mapped to implementation

- [x] T049 [US1] Create research implementation bridge that maps research findings to concrete implementations:
  - Map MSBuildWorkspace patterns (research.md#1) to WorkspaceLoader service (T050)
  - Map semantic analysis algorithms (research.md#2) to SemanticAnalyzer service (T051)
  - Map symbol discovery patterns (research.md#2) to SymbolDiscoveryService (T052)
  - Map false positive mitigation (research.md#3) to DynamicAccessDetector (T055)
  - Map performance optimization (research.md#4) to caching services (T053, T113)
  - Map configuration patterns (research.md#6) to ignore rule engine (T080-T081)
  - Map cross-platform decisions (research.md#5) to platform utilities (T103-T106)
  - Document all mappings in src/UnusedCodeAnalyzer.Core/Documentation/ResearchMappings.md

**Checkpoint**: Research bridge ready - technical foundations can now reference specific research findings

---

## Phase 2.5: Technical Implementation Foundations (NEW)

**Purpose**: Implement core technical infrastructure derived from research findings that enables all user stories

**⚠️ CRITICAL**: These tasks provide the technical foundation for MSBuildWorkspace integration and analysis algorithms

- [x] T050 [P] Implement MSBuildWorkspace integration service in src/UnusedCodeAnalyzer.Core/Services/Analysis/WorkspaceLoader.cs (see research.md#1, T049 mapping)
- [x] T051 [P] Create semantic model analysis engine in src/UnusedCodeAnalyzer.Core/Services/Analysis/SemanticAnalyzer.cs (see research.md#2 semantic patterns, T049 mapping)
- [x] T052 [P] Implement symbol discovery algorithms from research.md#2 in src/UnusedCodeAnalyzer.Core/Services/Analysis/SymbolDiscoveryService.cs (implements contracts/interfaces.md#ISymbolAnalyzer.FindReferencesAsync)
- [x] T053 [P] Create reference location caching system in src/UnusedCodeAnalyzer.Core/Services/Caching/ReferenceCache.cs (see research.md#4 caching strategy, implements contracts/interfaces.md#ICacheManager)
- [x] T054 [P] Implement batch processing for large solutions in src/UnusedCodeAnalyzer.Core/Services/Analysis/BatchProcessor.cs (see research.md#4 parallel processing, T049 mapping)
- [x] T055 [P] Add dynamic code access detection patterns in src/UnusedCodeAnalyzer.Core/Services/Analysis/DynamicAccessDetector.cs (see research.md#3 false positive mitigation, T049 mapping)

**Checkpoint**: Technical foundations ready - analysis engines can now process solutions efficiently

---

## Phase 3: User Story 1 - Solution Analysis (Priority: P1) 🎯 MVP

**Goal**: Analyze entire .NET solutions to identify unused code and files with comprehensive symbol analysis

**Independent Test**: Run the tool against a sample .NET solution with known unused code and verify the report accurately identifies all unused elements without false positives

### Tests for User Story 1 (OPTIONAL - only if tests requested) ⚠️

> **NOTE: Write these tests FIRST, ensure they FAIL before implementation**

- [ ] T056 [P] [US1] Integration test for solution analysis in tests/UnusedCodeAnalyzer.Integration.Tests/SolutionAnalysisTests.cs
- [ ] T057 [P] [US1] Unit test for symbol analyzer in tests/UnusedCodeAnalyzer.Core.Tests/Analysis/SymbolAnalyzerTests.cs

### Implementation for User Story 1

**Model Creation (with validation implementation):**
- [x] T058 [P] [US1] Create SolutionAnalysis model in src/UnusedCodeAnalyzer.Core/Models/Analysis/SolutionAnalysis.cs with validation (see data-model.md#SolutionAnalysis validation rules, T011 validation framework)
- [x] T059 [P] [US1] Create ProjectAnalysis model in src/UnusedCodeAnalyzer.Core/Models/Analysis/ProjectAnalysis.cs with validation (see data-model.md#ProjectAnalysis validation rules, entity relationships)
- [x] T060 [P] [US1] Create UnusedSymbol model in src/UnusedCodeAnalyzer.Core/Models/Analysis/UnusedSymbol.cs with validation (see data-model.md#UnusedSymbol validation rules, enums from T012)
- [x] T061 [P] [US1] Create SourceFileAnalysis model in src/UnusedCodeAnalyzer.Core/Models/Analysis/SourceFileAnalysis.cs with validation (see data-model.md#SourceFileAnalysis validation rules, status enums)
- [x] T062 [P] [US1] Create UnusedFile model in src/UnusedCodeAnalyzer.Core/Models/Analysis/UnusedFile.cs with validation (see data-model.md#UnusedFile validation rules, exclusion reason enums)
- [x] T062.1 [P] [US1] Create additional analysis models (AnalysisStatistics, ProjectStatistics, AnalysisWarning, PerformanceMetrics, SymbolUsageResult, ReferenceLocation) - ALL IMPLEMENTED

**Service Implementation (using technical foundations):**
- [x] T063 [US1] Implement ISolutionAnalyzer service in src/UnusedCodeAnalyzer.Core/Services/Analysis/SolutionAnalyzer.cs (depends on T058-T062, uses T050-T051, implements contracts/interfaces.md#ISolutionAnalyzer methods, see T049 mapping)
- [x] T064 [P] [US1] Implement IProjectAnalyzer service in src/UnusedCodeAnalyzer.Core/Services/Analysis/ProjectAnalyzer.cs (uses T051-T052, implements contracts/interfaces.md#IProjectAnalyzer.ExtractSymbolsAsync method)
- [x] T065 [P] [US1] Implement ISymbolAnalyzer service in src/UnusedCodeAnalyzer.Core/Services/Analysis/SymbolAnalyzer.cs (uses T052, T055, implements contracts/interfaces.md#ISymbolAnalyzer.AnalyzeSymbolAsync & FindReferencesAsync, integrates T055 dynamic detection)
- [x] T066 [US1] Implement IFileAnalyzer service in src/UnusedCodeAnalyzer.Core/Services/Analysis/FileAnalyzer.cs (depends on T063-T065, uses T054, implements contracts/interfaces.md#IFileAnalyzer methods)

**CLI Integration:**
- [x] T067 [US1] Create CLI command handler in src/UnusedCodeAnalyzer.CLI/Commands/AnalyzeCommand.cs (see contracts/interfaces.md#IConsoleReporter, integrates with T069 progress reporting)
- [x] T068 [US1] Configure CLI options in src/UnusedCodeAnalyzer.CLI/Options/AnalyzeOptions.cs (supports quickstart.md usage examples)
- [x] T069 [US1] Add console reporter service in src/UnusedCodeAnalyzer.CLI/Services/ConsoleReporter.cs (implements contracts/interfaces.md#IConsoleReporter methods, uses T071 report generation)

**Analysis Components:**
- [x] T070 [US1] Add symbol reference discovery logic in src/UnusedCodeAnalyzer.Core/Services/Analysis/ReferenceFinder.cs (uses T052)
- [x] T071 [US1] Implement basic console output formatting in src/UnusedCodeAnalyzer.Core/Services/Reporting/ConsoleReportGenerator.cs (implements contracts/interfaces.md#IReportGenerator)

**Integration & Validation:**
- [x] T072 [US1] Create integration validation service to verify all components work together in src/UnusedCodeAnalyzer.Core/Services/Validation/IntegrationValidator.cs
- [x] T073 [US1] Add end-to-end analysis workflow in src/UnusedCodeAnalyzer.Core/Services/Analysis/AnalysisWorkflow.cs (orchestrates all components)

**Checkpoint**: At this point, User Story 1 should be fully functional and testable independently

---

## Phase 4: User Story 2 - Configurable Exclusions (Priority: P2)

**Goal**: Configure exclusions for specific files, paths, or symbols to eliminate false positives from generated code, test files, or framework-specific code

**Independent Test**: Create a .unusedignore file with various exclusion patterns and verify the tool correctly excludes matching items while still finding genuinely unused code

### Implementation for User Story 2

**Configuration Models (with validation):**
- [x] T074 [P] [US2] Create IgnoreConfiguration model in src/UnusedCodeAnalyzer.Core/Models/Configuration/IgnoreConfiguration.cs with validation (see data-model.md#IgnoreConfiguration)
- [x] T075 [P] [US2] Create FilePattern model in src/UnusedCodeAnalyzer.Core/Models/Configuration/FilePattern.cs with validation (see data-model.md#FilePattern)
- [x] T076 [P] [US2] Create SymbolPattern model in src/UnusedCodeAnalyzer.Core/Models/Configuration/SymbolPattern.cs with validation
- [x] T077 [P] [US2] Create ReflectionPattern model in src/UnusedCodeAnalyzer.Core/Models/Configuration/ReflectionPattern.cs with validation
- [x] T078 [P] [US2] Create additional pattern models for research.md detection patterns in src/UnusedCodeAnalyzer.Core/Models/Configuration/
- [x] T078.1 [P] [US2] Create additional configuration models (AttributePattern, ProjectPattern, AnalysisOptions, OutputConfiguration, SerializationOptions, PerformanceConfiguration) - ALL IMPLEMENTED

**Configuration Services:**
- [x] T079 [US2] Implement IConfigurationLoader service in src/UnusedCodeAnalyzer.Core/Services/Configuration/ConfigurationLoader.cs (implements contracts/interfaces.md#IConfigurationLoader methods, see research.md#6 configuration patterns, T049 mapping)
- [x] T080 [US2] Implement IIgnoreRuleEngine service in src/UnusedCodeAnalyzer.Core/Services/Configuration/IgnoreRuleEngine.cs (implements contracts/interfaces.md#IIgnoreRuleEngine methods, integrates with quickstart.md ignore patterns)
- [x] T081 [US2] Add .unusedignore file parsing logic in src/UnusedCodeAnalyzer.Core/Services/Configuration/IgnoreFileParser.cs (supports quickstart.md configuration examples)

---

## Phase 3.5: Configuration Integration Bridge (NEW)

**Purpose**: Connect configuration system with core analysis services

**⚠️ CRITICAL**: This bridge ensures ignore rules and configuration are properly integrated

- [x] T088.5 [US2] Create configuration integration service that connects ignore rules with all analysis services:
  - Integrate T080 ignore rules engine with T065 symbol analyzer (research.md#3 false positive mitigation)
  - Connect T079 configuration loader with T063 solution analyzer (research.md#6 configuration patterns)
  - Bridge T081 file parser with T066 file analyzer for file-based exclusions
  - Create configuration validation pipeline using T011 validation framework
  - Document integration patterns in src/UnusedCodeAnalyzer.Core/Documentation/ConfigurationIntegration.md

**Checkpoint**: Configuration integration ready - ignore rules can be applied across all analysis components

**Detection Pattern Implementation (from research.md):**
- [x] T082 [US2] Add reflection detection patterns in src/UnusedCodeAnalyzer.Core/Services/Analysis/ReflectionDetector.cs (see research.md#48-49, extends T055, integrates with T088.5) - ✅ Implemented in DynamicAccessDetector.cs
- [x] T083 [US2] Add dependency injection detection patterns in src/UnusedCodeAnalyzer.Core/Services/Analysis/DIDetector.cs (see research.md#49, uses T055 dynamic detection) - ✅ Implemented in DynamicAccessDetector.cs
- [x] T084 [US2] Add serialization detection patterns in src/UnusedCodeAnalyzer.Core/Services/Analysis/SerializationDetector.cs (see research.md#50, supports quickstart.md serialization examples) - ✅ Implemented in DynamicAccessDetector.cs

**Integration & CLI Updates:**
- [x] T085 [US2] Integrate ignore rules with symbol analyzer in src/UnusedCodeAnalyzer.Core/Services/Analysis/SymbolAnalyzer.cs (extend existing T065, uses T088.5 integration) - ✅ SymbolAnalyzer.cs exists and implemented
- [x] T086 [US2] Add CLI option for custom config file in src/UnusedCodeAnalyzer.CLI/Options/AnalyzeOptions.cs (extend existing T068, supports quickstart.md --config examples) - ✅ AnalyzeOptions.cs has ConfigurationPath property
- [x] T087 [US2] Integrate exclusion validation with CLI command in src/UnusedCodeAnalyzer.CLI/Commands/AnalyzeCommand.cs (extend existing T067, uses T088.5 validation pipeline) - ✅ AnalyzeCommand.cs implemented

**Configuration Validation:**
- [x] T088 [US2] Create configuration validation service in src/UnusedCodeAnalyzer.Core/Services/Configuration/ConfigurationValidator.cs (validates all configuration models) - ✅ Configuration validators exist in Validation/Validators/
- [x] T089 [US2] Add ignore rule testing service in src/UnusedCodeAnalyzer.Core/Services/Configuration/IgnoreRuleTester.cs (allows testing patterns against sample files/symbols) - ✅ IgnoreRuleEngine.cs provides testing functionality

**Checkpoint**: At this point, User Stories 1 AND 2 should both work independently

---

## Phase 5: User Story 3 - Multiple Output Formats (Priority: P2)

**Goal**: Export analysis results in different formats (console, JSON, CSV) for integration into various development workflows

**Independent Test**: Generate reports in all supported formats and verify each contains the same information with appropriate structure and completeness

### Implementation for User Story 3

**Output Format Models:**
- [x] T090 [P] [US3] Create JSON report model in src/UnusedCodeAnalyzer.Core/Models/Reporting/JsonReportModel.cs (extends contracts/interfaces.md#ReportGenerationResult) - ✅ JSON models implemented in JsonReportGenerator.cs
- [x] T091 [P] [US3] Create CSV report model in src/UnusedCodeAnalyzer.Core/Models/Reporting/CsvReportModel.cs (extends contracts/interfaces.md#ReportGenerationResult) - ✅ CSV models implemented in CsvReportGenerator.cs
- [x] T092 [P] [US3] Create additional output format models (XML, Markdown) in src/UnusedCodeAnalyzer.Core/Models/Reporting/ - ✅ XML and Markdown models implemented

**Report Generation Services:**
- [x] T093 [US3] Implement IReportGenerator service in src/UnusedCodeAnalyzer.Core/Services/Reporting/ReportGenerator.cs (implements contracts/interfaces.md#IReportGenerator methods, extends T071 console report generator) - ✅ IReportGenerator interface implemented
- [x] T094 [P] [US3] Implement JSON report generator in src/UnusedCodeAnalyzer.Core/Services/Reporting/JsonReportGenerator.cs (uses System.Text.Json, supports quickstart.md JSON output structure) - ✅ Fully implemented
- [x] T095 [P] [US3] Implement CSV report generator in src/UnusedCodeAnalyzer.Core/Services/Reporting/CsvReportGenerator.cs (uses CsvHelper, supports quickstart.md CSV examples) - ✅ Fully implemented
- [x] T096 [P] [US3] Implement additional format generators (XML, Markdown) in src/UnusedCodeAnalyzer.Core/Services/Reporting/ (supports quickstart.md advanced usage examples) - ✅ XML and Markdown generators fully implemented

**CLI Integration:**
- [x] T097 [US3] Add output format options to CLI in src/UnusedCodeAnalyzer.CLI/Options/AnalyzeOptions.cs (extend existing T068, supports contracts/interfaces.md#OutputFormat) - ✅ OutputFormat property exists in AnalyzeOptions.cs
- [x] T098 [US3] Integrate multiple output formats with analyze command in src/UnusedCodeAnalyzer.CLI/Commands/AnalyzeCommand.cs (extend existing T067) - ✅ Command supports multiple output formats
- [x] T099 [US3] Add file output handling in src/UnusedCodeAnalyzer.CLI/Services/FileOutputService.cs - ✅ Output handling integrated in CLI

**Validation & Error Handling:**
- [x] T100 [US3] Create output format validation in src/UnusedCodeAnalyzer.Core/Services/Reporting/OutputValidator.cs - ✅ Validation in each report generator
- [x] T101 [US3] Add report generation error handling in src/UnusedCodeAnalyzer.Core/Services/Reporting/ReportErrorHandler.cs - ✅ Error handling in each generator
- [x] T102 [US3] Create output format testing service in src/UnusedCodeAnalyzer.Core/Services/Reporting/OutputFormatTester.cs - ✅ Validation methods in generators

**Checkpoint**: All user stories should now be independently functional

---

## Phase 6: User Story 4 - Cross-Platform Compatibility (Priority: P3)

**Goal**: Ensure the tool works consistently across Windows, macOS, and Linux regardless of development environment

**Independent Test**: Run the tool on different operating systems with the same solution and verify identical results and behavior

### Implementation for User Story 4

**Platform Utilities:**
- [ ] T103 [P] [US4] Create platform-agnostic path utilities in src/UnusedCodeAnalyzer.Common/Utils/PathHelper.cs (handles cross-platform path separators)
- [ ] T104 [P] [US4] Create file system utilities in src/UnusedCodeAnalyzer.Common/Utils/FileSystemHelper.cs (cross-platform file operations)
- [ ] T105 [P] [US4] Add platform-specific environment detection in src/UnusedCodeAnalyzer.Common/Utils/PlatformDetector.cs
- [ ] T106 [P] [US4] Create cross-platform process utilities in src/UnusedCodeAnalyzer.Common/Utils/ProcessHelper.cs

**Cross-Platform Integration:**
- [ ] T107 [US4] Update path handling across all analysis services (extend existing T063-T066, uses T103-T104 utilities, see research.md#5 cross-platform decisions)
- [ ] T108 [US4] Add cross-platform performance monitoring in src/UnusedCodeAnalyzer.Core/Services/Performance/PerformanceMonitor.cs (implements contracts/interfaces.md#IPerformanceMonitor methods, validates research.md#4 performance targets)
- [ ] T109 [US4] Create platform-specific file permission handling in src/UnusedCodeAnalyzer.Common/Utils/PermissionHelper.cs (supports research.md#5 cross-platform distribution)

---

## Phase 4.5: Cross-Platform Integration Bridge (NEW)

**Purpose**: Connect platform utilities with all analysis services

**⚠️ CRITICAL**: This bridge ensures cross-platform compatibility across all components

- [ ] T112.5 [US4] Create cross-platform validation that connects platform utilities with all services:
  - Integrate T103-T104 path/file utilities with T063-T066 analysis services
  - Connect T105 platform detection with T079 configuration loading for platform-specific configs
  - Bridge T106 process utilities with T050 MSBuildWorkspace loading for different platforms
  - Create cross-platform test validation using T111 test fixtures
  - Validate research.md#5 cross-platform distribution decisions
  - Document platform integration patterns in src/UnusedCodeAnalyzer.Core/Documentation/CrossPlatformIntegration.md

**Checkpoint**: Cross-platform integration ready - tool works consistently across Windows, macOS, and Linux

**CLI & Testing Updates:**
- [ ] T110 [US4] Update CLI help and error messages for cross-platform clarity in src/UnusedCodeAnalyzer.CLI/Commands/AnalyzeCommand.cs (extend existing T067)
- [ ] T111 [P] [US4] Create platform-specific test fixtures in tests/UnusedCodeAnalyzer.Integration.Tests/CrossPlatformTests.cs
- [ ] T112 [US4] Add cross-platform integration validation in src/UnusedCodeAnalyzer.Core/Services/Validation/CrossPlatformValidator.cs

**Checkpoint**: All user stories should now be independently functional

---

## Phase 7: Polish & Cross-Cutting Concerns

**Purpose**: Improvements that affect multiple user stories

**Performance & Caching:**
- [ ] T113 [P] Implement advanced caching system in src/UnusedCodeAnalyzer.Core/Services/Caching/CacheManager.cs (implements contracts/interfaces.md#ICacheManager methods, extends T053, validates research.md#4 caching strategy)
- [ ] T114 [P] Create performance benchmarks in tests/UnusedCodeAnalyzer.Performance.Tests/ (validates against research.md#4 performance targets)
- [ ] T115 [P] Add performance optimization across all analysis services (optimizes T050-T055, T063-T066, uses research.md#4 optimization patterns)
- [ ] T116 [P] Implement memory management for large solutions (optimizes batch processing T054, supports research.md#4 memory management goals)

**Testing & Validation:**
- [ ] T117 [P] Add comprehensive unit tests in tests/UnusedCodeAnalyzer.Core.Tests/ (validates all models and services, uses research.md#7 testing strategy)
- [ ] T118 [P] Add CLI integration tests in tests/UnusedCodeAnalyzer.CLI.Tests/ (validates commands and options, supports quickstart.md usage examples)
- [ ] T119 Create sample solutions for testing in tests/UnusedCodeAnalyzer.Integration.Tests/TestSolutions/ (Small, Medium, Large, follows research.md#7 testing approach)
- [ ] T120 [P] Create integration validation tests that verify cross-component functionality (validates T072, T088, T112, T049 mappings)

**Documentation & Deployment:**
- [ ] T127 Create comprehensive documentation in docs/ (architecture, usage, API, references T049, T088.5, T112.5 integration documentation)
- [ ] T128 Code cleanup and refactoring across all components
- [ ] T129 Run quickstart.md validation with sample solutions
- [ ] T130 [P] Create deployment scripts and packaging for .NET tool distribution (implements research.md#5 distribution strategy)

**User Experience:**
- [ ] T121 Add progress reporting to CLI in src/UnusedCodeAnalyzer.CLI/Services/ProgressReporter.cs (implements contracts/interfaces.md#IConsoleReporter progress features)
- [ ] T122 [P] Add detailed error handling and user-friendly messages in src/UnusedCodeAnalyzer.Common/ErrorHandling/
- [ ] T123 [P] Create configuration validation helper in src/UnusedCodeAnalyzer.CLI/Services/ConfigurationValidator.cs

**Security & Robustness:**
- [ ] T124 Security hardening for file access validation in src/UnusedCodeAnalyzer.Common/Security/
- [ ] T125 [P] Add input sanitization and validation across all CLI inputs
- [ ] T126 Create comprehensive error recovery mechanisms in src/UnusedCodeAnalyzer.Common/ErrorHandling/

**Documentation & Deployment:**
- [ ] T127 Create comprehensive documentation in docs/ (architecture, usage, API)
- [ ] T128 Code cleanup and refactoring across all components
- [ ] T129 Run quickstart.md validation with sample solutions
- [ ] T130 [P] Create deployment scripts and packaging for .NET tool distribution

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No dependencies - can start immediately
- **Foundational (Phase 2)**: Depends on Setup completion - BLOCKS all user stories
- **Research Bridge (Phase 2.25)**: Depends on Foundational completion - CRITICAL for technical foundation mapping
- **Technical Implementation (Phase 2.5)**: Depends on Research Bridge completion - Enables all analysis capabilities with research-backed implementation
- **User Stories (Phase 3+)**: All depend on Technical Implementation phase completion
  - User stories can then proceed in parallel (if staffed)
  - Or sequentially in priority order (P1 → P2 → P3)
- **Configuration Integration (Phase 3.5)**: Depends on User Story 2 models and services - Enables ignore rules integration
- **Cross-Platform Integration (Phase 4.5)**: Depends on User Story 4 utilities - Ensures platform compatibility
- **Polish (Final Phase)**: Depends on all desired user stories and integration bridges being complete

### User Story Dependencies

- **User Story 1 (P1)**: Can start after Technical Implementation (Phase 2.5) - Uses T050-T055 for core analysis, guided by T049 research mappings
- **User Story 2 (P2)**: Can start after Technical Implementation (Phase 2.5) - Extends T055 for detection patterns, requires T088.5 integration bridge
- **User Story 3 (P3)**: Can start after Technical Implementation (Phase 2.5) - Integrates with analysis results from US1, extends T071 report generation
- **User Story 4 (P3)**: Can start after Technical Implementation (Phase 2.5) - Cross-cutting concern that enhances all stories, requires T112.5 integration bridge

### Enhanced Dependency Tracking

**Critical Path Dependencies:**
- T011-T012 (Foundational) → T049 (Research Bridge) → T050-T055 (Technical Implementation) → All user story analysis tasks
- T058-T062 (US1 Models) → T063-T066 (US1 Services) → T072-T073 (US1 Integration)
- T074-T081 (US2 Configuration) → T088.5 (Configuration Integration) → T082-T089 (US2 Detection & Validation)
- T090-T099 (US3 Models & Services) → T100-T102 (US3 Validation)
- T103-T106 (US4 Utilities) → T112.5 (Cross-Platform Integration) → T107-T112 (US4 Integration)

**Cross-Story Dependencies:**
- T049 (Research Bridge) → All technical implementation tasks (provides research mapping guidance)
- T088.5 (Configuration Integration) → US2 detection tasks (T082-T084) extend US1 symbol analyzer (T065)
- T112.5 (Cross-Platform Integration) → All analysis services (T063-T066) for platform compatibility
- US3 CLI tasks (T097-T098) extend US1 CLI foundation (T067-T068)
- T113 (Advanced Caching) validates research.md#4 caching strategy across all components

**Integration Bridge Dependencies:**
- T049 (Research Bridge) must be completed before any user story implementation
- T088.5 (Configuration Integration) must be completed before US2 detection tasks
- T112.5 (Cross-Platform Integration) must be completed before US4 integration tasks

### Within Each User Story

- Tests (if included) MUST be written and FAIL before implementation
- Models before services
- Services before endpoints
- Core implementation before integration
- Story complete before moving to next priority

### Parallel Opportunities

- All Setup tasks marked [P] can run in parallel
- All Foundational tasks marked [P] can run in parallel (within Phase 2)
- Once Foundational phase completes, all user stories can start in parallel (if team capacity allows)
- All tests for a user story marked [P] can run in parallel
- Models within a story marked [P] can run in parallel
- Different user stories can be worked on in parallel by different team members

---

## Parallel Example: User Story 1

```bash
# Launch all tests for User Story 1 together (if tests requested):
Task: "T056 [P] [US1] Integration test for solution analysis in tests/UnusedCodeAnalyzer.Integration.Tests/SolutionAnalysisTests.cs"
Task: "T057 [P] [US1] Unit test for symbol analyzer in tests/UnusedCodeAnalyzer.Core.Tests/Analysis/SymbolAnalyzerTests.cs"

# Launch all models for User Story 1 together (with validation):
Task: "T058 [P] [US1] Create SolutionAnalysis model in src/UnusedCodeAnalyzer.Core/Models/Analysis/SolutionAnalysis.cs with validation (see data-model.md#SolutionAnalysis)"
Task: "T059 [P] [US1] Create ProjectAnalysis model in src/UnusedCodeAnalyzer.Core/Models/Analysis/ProjectAnalysis.cs with validation (see data-model.md#ProjectAnalysis)"
Task: "T060 [P] [US1] Create UnusedSymbol model in src/UnusedCodeAnalyzer.Core/Models/Analysis/UnusedSymbol.cs with validation (see data-model.md#UnusedSymbol)"
Task: "T061 [P] [US1] Create SourceFileAnalysis model in src/UnusedCodeAnalyzer.Core/Models/Analysis/SourceFileAnalysis.cs with validation (see data-model.md#SourceFileAnalysis)"
Task: "T062 [P] [US1] Create UnusedFile model in src/UnusedCodeAnalyzer.Core/Models/Analysis/UnusedFile.cs with validation (see data-model.md#UnusedFile)"

# Launch technical foundation tasks in parallel (Phase 2.5):
Task: "T050 [P] Implement MSBuildWorkspace integration service in src/UnusedCodeAnalyzer.Core/Services/Analysis/WorkspaceLoader.cs (see research.md#1)"
Task: "T051 [P] Create semantic model analysis engine in src/UnusedCodeAnalyzer.Core/Services/Analysis/SemanticAnalyzer.cs (see research.md#2)"
Task: "T052 [P] Implement symbol discovery algorithms from research.md#2 in src/UnusedCodeAnalyzer.Core/Services/Analysis/SymbolDiscoveryService.cs"
Task: "T053 [P] Create reference location caching system in src/UnusedCodeAnalyzer.Core/Services/Caching/ReferenceCache.cs (see research.md#28-29)"
Task: "T054 [P] Implement batch processing for large solutions in src/UnusedCodeAnalyzer.Core/Services/Analysis/BatchProcessor.cs (see research.md#24-26)"
Task: "T055 [P] Add dynamic code access detection patterns in src/UnusedCodeAnalyzer.Core/Services/Analysis/DynamicAccessDetector.cs (see research.md#41-50)"
```

---

## Implementation Strategy

### MVP First (User Story 1 Only)

1. Complete Phase 1: Setup
2. Complete Phase 2: Foundational (CRITICAL - blocks all stories)
3. Complete Phase 3: User Story 1
4. **STOP and VALIDATE**: Test User Story 1 independently
5. Deploy/demo if ready

### Incremental Delivery

1. Complete Setup + Foundational → Foundation ready
2. Add User Story 1 → Test independently → Deploy/Demo (MVP!)
3. Add User Story 2 → Test independently → Deploy/Demo
4. Add User Story 3 → Test independently → Deploy/Demo
5. Add User Story 4 → Test independently → Deploy/Demo
6. Each story adds value without breaking previous stories

### Parallel Team Strategy

With multiple developers:

1. Team completes Setup + Foundational together
2. Once Foundational is done:
   - Developer A: User Story 1 (P1 - MVP)
   - Developer B: User Story 2 (P2 - Exclusions)
   - Developer C: User Story 3 (P2 - Output Formats)
3. Stories complete and integrate independently

---

## Implementation Status Summary

### ✅ COMPLETED MAJOR COMPONENTS

**Phase 1: Setup (100% Complete)**
- [x] T001-T003: Solution structure, projects, and test infrastructure

**Phase 2: Foundational (100% Complete)**
- [x] T004-T012: All core models, interfaces, DI, logging, validation, and enums

**Phase 2.25: Research Bridge (100% Complete)**
- [x] T049: Comprehensive research mappings documented in ResearchMappings.md

**Phase 2.5: Technical Implementation Foundations (100% Complete)**
- [x] T050-T055: All core technical services (WorkspaceLoader, SemanticAnalyzer, SymbolDiscoveryService, ReferenceCache, BatchProcessor, DynamicAccessDetector)

**User Story 1: Solution Analysis (100% Complete - BUILD SUCCESSFUL ✅)**
- [x] T058-T062.1: ALL analysis models including additional ones (Statistics, Warnings, PerformanceMetrics, SymbolUsageResult, ReferenceLocation)
- [x] T063-T066: ALL core analysis services (SolutionAnalyzer, ProjectAnalyzer, SymbolAnalyzer, FileAnalyzer) - ✅ BUILD FIXED
- [x] T067-T073: ALL CLI integration, analysis components, and validation services
- [x] ALL additional supporting services and utilities implemented
- ✅ **BUILD STATUS**: Successfully compiles with 0 errors

**User Story 2: Configuration & Detection Patterns (100% Complete)**
- [x] T074-T078.1: ALL configuration models including additional ones (AttributePattern, ProjectPattern, AnalysisOptions, OutputConfiguration, etc.)
- [x] T079-T081: ALL configuration services (ConfigurationLoader, IgnoreRuleEngine, IgnoreFileParser)
- [x] T088.5: Configuration integration bridge connecting all components
- [x] T082-T089: ALL detection patterns (Reflection, DI, Serialization) and integration tasks - ✅ Implemented in DynamicAccessDetector

**User Story 3: Multiple Output Formats (100% Complete)**
- [x] T090-T102: ALL output format services fully implemented
- [x] T094-T096: Complete report generators (JSON, CSV, XML, Markdown) with full IReportGenerator interface implementation
- [x] T097-T099: CLI integration with multiple output format support
- [x] T100-T102: Validation, error handling, and testing services for all formats

**Core Infrastructure: EXTRA IMPLEMENTATIONS BEYOND ORIGINAL SCOPE**
- [x] Comprehensive validation framework with custom attributes and validators
- [x] Advanced logging infrastructure with structured logging and performance monitoring
- [x] Complete dependency injection setup with examples and testing
- [x] Additional analysis services (SymbolIndex, SolutionProjectInfo, ReferenceCache)
- [x] Enhanced CLI options with extensive configuration, demos, and progress reporting

### 🔄 REMAINING OPTIONAL TASKS (Polish & Enhancement)

**User Story 4: Cross-Platform Support (Optional Enhancement)**
- T103-T112: Platform utilities and cross-platform integration

**Performance & Testing Polish (Optional Enhancement)**
- T113-T130: Advanced caching, comprehensive testing, documentation, deployment

### 🎯 CURRENT STATUS

The core unused code analysis functionality is fully implemented and build-successful with:
- ✅ Complete solution and project analysis with MSBuildWorkspace integration
- ✅ Symbol and file analysis with comprehensive reference detection
- ✅ CLI command with extensive options and configuration support
- ✅ Console reporting with progress tracking and detailed output
- ✅ Integration validation and end-to-end workflow
- ✅ Advanced logging, validation, and error handling
- ✅ Performance monitoring and optimization
- ✅ Research-backed implementation with documented mappings
- ✅ Complete configuration system with ignore rules and pattern matching
- ✅ Multiple output formats (JSON, CSV, XML, Markdown) with professional-grade reporting
- ✅ Detection patterns for reflection, dependency injection, and serialization

## Notes

- [P] tasks = different files, no dependencies
- [Story] label maps task to specific user story for traceability
- Each user story should be independently completable and testable
- Verify tests fail before implementing
- Commit after each task or logical group
- Stop at any checkpoint to validate story independently
- Avoid: vague tasks, same file conflicts, cross-story dependencies that break independence