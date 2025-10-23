# Unused Code & File Reporter Constitution

## Core Principles

### I. Report-Only Safety (NON-NEGOTIABLE)
The tool must never modify source code by default. Its purpose is **analysis and reporting only**, not automated cleanup. Any future destructive behavior must be strictly opt-in and isolated.

### II. Whole-Solution Analysis
The tool must analyze the **entire .NET solution** including **all subprojects**. Cross-project references must be resolved to accurately determine true unused code and files.

### III. Accuracy with Transparency
Results must be **explainable and traceable**. Each unused item must include contextual metadata (project, file path, symbol name) to give developers full confidence in evaluating results.

### IV. Developer Control & Trust
Developers must stay in control of decisions—**no surprises**. The tool assists clean-up but never enforces opinions. False positives must be minimized and results must encourage safe manual review.

### V. Practical Extensibility
Design must allow incremental growth (e.g., idle code detection, resource scanning, IDE plugins, CI support) without rewrites. Modularity and layered design are essential.

## Additional Constraints

- **Cross-platform**: Must run consistently on Windows, macOS, and Linux.
- **.NET SDK Compatibility**: Must support SDK-style .csproj projects on .NET 6+.
- **Performance Baseline**: Must scale to **1k+ source files** and **multiple projects** with reasonable runtime (<30s target).
- **Ignore System**: Must support configurable ignore rules via `.unusedignore` file patterns.
- **False Positive Mitigation**: Tool must support exclusion of DI/reflection use cases via configurable rules.

## Engineering Workflow

- **Quality First**: Each component must be unit-testable and clearly scoped.
- **Traceable Architecture**: Key design decisions must be documented.
- **Documentation Required**: Features must include usage examples before merge.
- **CLI-first Development**: The command-line interface is the primary user entry point.
- **Incremental Delivery**: Features must be delivered in independent vertical slices.

## Governance

- This constitution defines **non-negotiable project values**.
- All contributors must align implementation and design to this document.
- Any feature or change proposal must include a **Constitution Compliance Check**.
- Amendments require:
  1. Rationale
  2. Impact analysis
  3. Version bump
  4. Maintainer approval

**Version**: 1.0.0 | **Ratified**: 2025-02-14 | **Last Amended**: 2025-02-14
