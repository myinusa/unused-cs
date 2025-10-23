# Quick Start Guide: Unused Code & File Reporter

**Purpose**: Quick start guide for users and developers to understand and use the tool

## Installation

### Global Installation
```bash
# Install as a global .NET tool
dotnet tool install --global UnusedCodeAnalyzer

# Verify installation
unused-code --version
```

### Local Installation
```bash
# Install as a local tool for your repository
dotnet new tool-manifest
dotnet tool install UnusedCodeAnalyzer --local

# Run with local tool
dotnet unused-code analyze MySolution.sln
```

## Basic Usage

### Analyze a Solution
```bash
# Analyze current directory solution
unused-code analyze

# Analyze specific solution file
unused-code analyze MySolution.sln

# Show results in console (default)
unused-code analyze MySolution.sln --output console

# Generate JSON report
unused-code analyze MySolution.sln --output report.json --format json

# Generate CSV report
unused-code analyze MySolution.sln --output report.csv --format csv
```

### Common Options
```bash
# Verbose output with progress
unused-code analyze MySolution.sln --verbose

# Quiet mode (minimal output)
unused-code analyze MySolution.sln --quiet

# Exclude test projects
unused-code analyze MySolution.sln --exclude-tests

# Use custom configuration file
unused-code analyze MySolution.sln --config custom-unusedignore
```

## Configuration

### Create .unusedignore File
Create a `.unusedignore` file in your solution root to exclude files, symbols, or patterns:

```text
# .unusedignore file

# Exclude generated files
file: **/Generated/**/*.cs
file: **/obj/**/*.cs
file: **/*Designer.cs

# Exclude test files
file: **/*Test*.cs
file: **/*Tests*.cs

# Exclude specific symbols
symbol: *[Test]*
symbol: *Mock*

# Exclude entire projects
project: *.Tests.csproj
project: *.Integration.csproj

# Reflection patterns to respect
reflection: DIContainer.Register*
reflection: Configuration.Bind*

# Attributes that indicate dynamic usage
attribute: *[Inject]*
attribute: *[FromServices]*
attribute: *[JsonSerializable]*
```

### Configuration Examples

#### Web API Project
```text
# Exclude web API infrastructure
file: **/Program.cs
file: **/Startup.cs
file: **/appsettings*.cs

# Exclude controller patterns (DI usage)
symbol: *Controller
attribute: *[ApiController]*

# Exclude configuration binding
reflection: binder.Bind*
```

#### Library Project
```text
# Exclude public API surface (may be used by external consumers)
symbol: Public*.*

# Exclude serialization classes
attribute: *[DataContract]*
attribute: *[Serializable]*
attribute: *[JsonSerializable]*
```

## Output Examples

### Console Output
```
Analyzing solution: MySolution.sln
Found 12 projects, 248 files

Progress: ████████████████████████████████ 100%

Solution Analysis Results
========================
Projects: 12
Files Analyzed: 248
Symbols Analyzed: 1,847
Analysis Time: 2.3 seconds

Unused Files: 3
├── src/OldFeature/LegacyHelper.cs (142 LOC)
├── tests/MockData/UnusedMocks.cs (89 LOC)
└── generated/Deprecated/OldGenerated.cs (1,256 LOC)

Unused Symbols: 47
├── Classes: 12
├── Methods: 28
├── Properties: 5
└── Fields: 2

Most Unused Project: src/LegacySystem (31 unused symbols)

Recommendations:
- Consider removing src/OldFeature/LegacyHelper.cs (142 LOC)
- Review unused symbols in LegacySystem project
- 23 symbols have low confidence - manual review recommended

Run with --verbose for detailed symbol-by-symbol breakdown
```

### JSON Output Structure
```json
{
  "solution": {
    "path": "C:/Projects/MySolution/MySolution.sln",
    "name": "MySolution",
    "analysisTime": "2025-10-23T10:30:00Z",
    "duration": "00:00:02.341",
    "statistics": {
      "totalProjects": 12,
      "totalFiles": 248,
      "totalSymbols": 1847,
      "unusedFiles": 3,
      "unusedSymbols": 47
    }
  },
  "projects": [
    {
      "name": "MyProject.Core",
      "unusedSymbols": [
        {
          "name": "OldUtility",
          "kind": "Class",
          "filePath": "src/Core/Utilities/OldUtility.cs",
          "lineNumber": 15,
          "confidence": "High",
          "reason": "NoReferences"
        }
      ],
      "unusedFiles": []
    }
  ],
  "warnings": [
    {
      "code": "LOW_CONFIDENCE",
      "message": "23 symbols have low confidence due to potential reflection usage",
      "severity": "Warning"
    }
  ]
}
```

## Advanced Usage

### CI/CD Integration
```bash
# Fail build if too much unused code is found
unused-code analyze MySolution.sln --threshold 5 --fail-on-excess

# Generate report for build artifacts
unused-code analyze MySolution.sln --output build-artifacts/unused-report.json --format json

# Compare with previous analysis
unused-code analyze MySolution.sln --compare baseline-report.json --output delta-report.json
```

### Performance Optimization
```bash
# Use cache for faster subsequent analyses
unused-code analyze MySolution.sln --cache-dir .unused-cache

# Limit analysis to specific projects
unused-code analyze MySolution.sln --include-project MyProject.Core --include-project MyProject.API

# Use parallel processing (default: CPU count)
unused-code analyze MySolution.sln --parallel 8
```

### Debug Mode
```bash
# Detailed debugging information
unused-code analyze MySolution.sln --debug --log-level trace

# Export analysis logs
unused-code analyze MySolution.sln --log-file analysis.log --verbose
```

## Troubleshooting

### Common Issues

#### "Project failed to load"
```bash
# Check MSBuild can load the solution
dotnet build MySolution.sln --verbosity normal

# Try restoring packages first
dotnet restore MySolution.sln
unused-code analyze MySolution.sln
```

#### "Too many false positives"
```bash
# Increase confidence threshold
unused-code analyze MySolution.sln --confidence-threshold high

# Add more exclusions to .unusedignore
echo "symbol: *[DependencyInject]*" >> .unusedignore
```

#### "Analysis is too slow"
```bash
# Use incremental analysis (cache previous results)
unused-code analyze MySolution.sln --cache

# Limit parallelism to reduce memory usage
unused-code analyze MySolution.sln --parallel 2
```

### Getting Help
```bash
# Show all available options
unused-code analyze --help

# Show version information
unused-code --version

# Show configuration template
unused-code config --template
```

## Integration Examples

### GitHub Actions
```yaml
- name: Analyze Unused Code
  run: |
    dotnet tool install --global UnusedCodeAnalyzer
    unused-code analyze MySolution.sln --output unused-report.json --format json
    unused-code analyze MySolution.sln --threshold 10 --fail-on-excess
```

### Azure DevOps
```yaml
- task: DotNetCoreCLI@2
  displayName: 'Analyze Unused Code'
  inputs:
    command: 'custom'
    custom: 'tool'
    arguments: 'run unused-code analyze MySolution.sln --threshold 5 --fail-on-excess'
```

This quick start guide provides essential information for users to get started with the Unused Code & File Reporter tool effectively.