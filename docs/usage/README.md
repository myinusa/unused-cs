# Usage Guide

This guide covers comprehensive usage of the Unused Code & File Reporter CLI tool.

## Installation

### Global Installation
```bash
dotnet tool install --global UnusedCodeAnalyzer
```

### Local Installation (Recommended for teams)
```bash
# Create tool manifest in your repository
dotnet new tool-manifest

# Install locally
dotnet tool install UnusedCodeAnalyzer --local

# Run locally
dotnet unused-code analyze
```

### Verify Installation
```bash
unused-code --version
```

## Basic Commands

### Analyze Current Solution
```bash
# Analyze the solution in the current directory
unused-code analyze

# Equivalent command with explicit path
unused-code analyze .
```

### Analyze Specific Solution
```bash
# Analyze a specific solution file
unused-code analyze MySolution.sln

# Analyze with absolute path
unused-code analyze /path/to/MySolution.sln
```

### Generate Reports
```bash
# Generate JSON report
unused-code analyze MySolution.sln --output json --output-file results.json

# Generate CSV report
unused-code analyze MySolution.sln --output csv --output-file results.csv

# Generate multiple formats
unused-code analyze MySolution.sln --output json,csv,markdown --output-dir ./reports
```

## Command Options

### Global Options
```bash
--version                    Show version information
--help, -h                  Show help information
--verbose, -v               Enable verbose output
--quiet, -q                 Minimal output (errors only)
```

### Analysis Options
```bash
# Basic analysis
unused-code analyze [solution-path] [options]

# Output format
--output <formats>          Output formats: console, json, csv, xml, markdown
--output-file <path>        Output file path
--output-dir <directory>    Output directory for multiple formats

# Configuration
--config <path>             Path to .unusedignore configuration file
--no-default-ignore         Don't use default ignore rules

# Performance
--max-memory <mb>           Maximum memory usage in MB (default: 1024)
--parallelism <n>           Number of parallel operations (default: CPU count)
--timeout <minutes>         Analysis timeout in minutes (default: 30)
--cache                     Enable caching for faster repeated analysis
--clear-cache               Clear analysis cache before starting

# Filtering
--include <patterns>        Include files matching patterns
--exclude <patterns>        Exclude files matching patterns
--project <patterns>        Include only specific projects
--skip-tests                Skip test projects

# Output control
--progress                  Show detailed progress information
--no-color                  Disable colored output
--min-confidence <level>    Minimum confidence level: low, medium, high
```

## Configuration Files

### .unusedignore File
Create a `.unusedignore` file in your solution root to customize analysis:

```gitignore
# Comments start with #
# This file specifies patterns to exclude from analysis

# File patterns (glob syntax)
**/*.generated.cs
**/obj/**/*.cs
**/bin/**/*.cs
**/*Designer.cs
**/*TemporaryGeneratedFile_*.cs

# Specific files
src/Legacy/LegacySystem.cs
docs/obsolete/**/*

# Symbol patterns (regex patterns)
Regex:Old[A-Z].*          # Symbols starting with "Old"
Regex:.*Test.*Helper$     # Symbols ending with "TestHelper"
Regex:IDisposable$         # All IDisposable implementations

# Namespace exclusions
Namespace:Microsoft.Extensions.*
Namespace:System.*
Namespace:Newtonsoft.*

# Attribute-based exclusions (reflection patterns)
Attribute:System.ObsoleteAttribute
Attribute:System.ComponentModel.Composition.ExportAttribute
Attribute:Newtonsoft.Json.JsonPropertyAttribute
Attribute:Microsoft.Extensions.DependencyInjection.InjectAttribute

# Dependency injection patterns
DI:RegisterType$
DI:RegisterInstance$
DI:AddSingleton$
DI:AddScoped$
DI:AddTransient$

# Serialization patterns
Serialization:JsonConstructor
Serialization:DataMemberAttribute
Serialization:DataContractAttribute
Serialization:XmlIncludeAttribute

# Project exclusions
Project:*.Tests
Project:*.IntegrationTests
Project:SampleProject.*

# Framework exclusions
Framework:Microsoft.*
Framework:System.*
```

### Configuration File Locations
The tool searches for `.unusedignore` files in this order:
1. `--config` command-line argument
2. Solution directory
3. Current working directory
4. User home directory (`.unusedignore`)

## Output Formats

### Console Output
Default console format with colors and progress:

```bash
unused-code analyze MySolution.sln
```

Output:
```
🔍 Analyzing solution: MySolution.sln (12 projects)...

█░░░░░░░░░░░░░░░░░░░░ 15% Loading solution...
████████████████████ 100% Analyzing projects...

✅ Analysis completed in 45.2 seconds

📊 Analysis Summary:
• Projects analyzed: 12
• Total files scanned: 1,847
• Total symbols analyzed: 25,392
• Unused symbols found: 156
• Unused files found: 23
• Analysis warnings: 7

🔍 Unused Files (23):
• src/Analytics/LegacyReporting.cs (3,421 bytes)
• src/Common/ObsoleteHelpers.cs (1,234 bytes)
• tests/Integration/OldTestSetup.cs (2,567 bytes)
• ...

💡 Unused Symbols by Project:

📁 CoreLibrary (45 unused symbols):
   • Class: LegacyDataProcessor (12 methods, 8 properties)
   • Method: CalculateOldMetrics() (line 234)
   • Property: ObsoleteConfig { get; set; } (line 156)
   • ...

📁 WebApi (38 unused symbols):
   • Class: OldApiController (8 methods, 5 properties)
   • Method: GetLegacyData() (line 89)
   • ...

⚠️  Warnings (7):
   • Could not analyze project: ExternalDependency (missing packages)
   • Large project detected: EnterpriseSolution (2.3M LOC) - may take longer
   • ...

💾 Report saved to: ./reports/unused-code-report.json
```

### JSON Output
```bash
unused-code analyze MySolution.sln --output json --output-file results.json
```

### CSV Output
```bash
unused-code analyze MySolution.sln --output csv --output-file results.csv
```

CSV columns:
- ProjectName,SymbolName,SymbolType,Accessibility,FilePath,LineNumber,Reason,ConfidenceLevel

### XML Output
```bash
unused-code analyze MySolution.sln --output xml --output-file results.xml
```

### Markdown Output
```bash
unused-code analyze MySolution.sln --output markdown --output-file results.md
```

## Advanced Usage Examples

### Performance Optimization
```bash
# Large solution with memory constraints
unused-code analyze LargeSolution.sln \
  --max-memory 2048 \
  --parallelism 4 \
  --timeout 60

# Fast analysis with caching
unused-code analyze MySolution.sln \
  --cache \
  --parallelism 8

# Analyze only specific projects
unused-code analyze MySolution.sln \
  --project "Core*" \
  --project "WebApi*" \
  --skip-tests
```

### Custom Filtering
```bash
# Include only specific file types
unused-code analyze MySolution.sln \
  --include "*.cs" \
  --exclude "*.Design.cs" \
  --exclude "*TemporaryGeneratedFile*"

# Exclude generated and test files
unused-code analyze MySolution.sln \
  --exclude "**/*.generated.cs" \
  --exclude "**/*Test*.cs" \
  --exclude "**/tests/**"
```

### CI/CD Integration
```bash
# CI-friendly output
unused-code analyze MySolution.sln \
  --output json,csv \
  --output-dir ./artifacts \
  --quiet \
  --min-confidence high

# Generate reports for PR comments
unused-code analyze MySolution.sln \
  --output markdown \
  --output-file pr-comment.md \
  --no-color
```

## Integration Examples

### GitHub Actions
```yaml
name: Analyze Unused Code
on: [push, pull_request]

jobs:
  analyze:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v3

      - name: Setup .NET
        uses: actions/setup-dotnet@v3
        with:
          dotnet-version: '8.0.x'

      - name: Install tool
        run: dotnet tool install UnusedCodeAnalyzer --global

      - name: Analyze solution
        run: |
          unused-code analyze . \
            --output json,csv \
            --output-dir ./reports \
            --min-confidence high

      - name: Upload reports
        uses: actions/upload-artifact@v3
        with:
          name: unused-code-reports
          path: ./reports/
```

### Azure DevOps Pipeline
```yaml
trigger:
  - main

pool:
  vmImage: 'ubuntu-latest'

steps:
  - task: UseDotNet@2
    inputs:
      packageType: 'sdk'
      version: '8.x'

  - script: |
      dotnet tool install UnusedCodeAnalyzer --global
      unused-code analyze . \
        --output json \
        --output-file $(Build.ArtifactStagingDirectory)/unused-code.json
    displayName: 'Analyze unused code'

  - task: PublishBuildArtifacts@1
    inputs:
      pathToPublish: '$(Build.ArtifactStagingDirectory)'
      artifactName: 'unused-code-reports'
```

### Pre-commit Hook
Create `.git/hooks/pre-commit`:
```bash
#!/bin/sh

echo "🔍 Analyzing unused code..."
unused-code analyze . --output json --quiet > /tmp/unused-code-report.json

if grep -q '"unusedSymbols":' /tmp/unused-code-report.json && \
   grep -v '"unusedSymbols": 0' /tmp/unused-code-report.json > /dev/null; then
  echo "⚠️  Unused code detected. Review /tmp/unused-code-report.json"
  echo "💡 Run 'unused-code analyze .' for detailed analysis"
  exit 1
fi

echo "✅ No unused code detected"
```

Make it executable:
```bash
chmod +x .git/hooks/pre-commit
```

## Troubleshooting

### Common Issues

#### Out of Memory
```bash
# Reduce memory usage
unused-code analyze LargeSolution.sln --max-memory 512

# Use cache to reduce memory pressure
unused-code analyze LargeSolution.sln --cache --max-memory 1024
```

#### Timeout Issues
```bash
# Increase timeout for large solutions
unused-code analyze LargeSolution.sln --timeout 120

# Reduce parallelism to avoid resource contention
unused-code analyze LargeSolution.sln --parallelism 2
```

#### Build Errors
```bash
# Restore packages before analysis
dotnet restore MySolution.sln
unused-code analyze MySolution.sln

# Skip problematic projects
unused-code analyze MySolution.sln --exclude "BrokenProject*"
```

#### Permission Issues
```bash
# Run with appropriate permissions
sudo unused-code analyze /protected/solution.sln

# Or use a different output directory
unused-code analyze MySolution.sln --output-dir ~/reports
```

### Debug Mode
```bash
# Enable verbose logging
unused-code analyze MySolution.sln --verbose

# Check configuration
unused-code analyze MySolution.sln --config .unusedignore --verbose

# Clear cache and retry
unused-code analyze MySolution.sln --clear-cache --verbose
```

### Getting Help
```bash
# Show general help
unused-code --help

# Show command-specific help
unused-code analyze --help

# Check version
unused-code --version
```

## Best Practices

### 1. Regular Analysis
- Run analysis weekly to catch unused code early
- Integrate with CI/CD pipelines for automated checks
- Use pre-commit hooks for immediate feedback

### 2. Configuration Management
- Use `.unusedignore` files in solution root
- Commit ignore files to version control
- Review and update ignore patterns regularly

### 3. Team Collaboration
- Share configuration files across team
- Use consistent confidence thresholds
- Document decisions about excluded code

### 4. Performance
- Enable caching for large solutions
- Use appropriate memory limits
- Consider analyzing projects separately for very large solutions

### 5. Review Process
- Start with high-confidence results
- Review medium-confidence items carefully
- Verify low-confidence items before removal
- Consider impact on dependencies and tests

## Output Reference

### Console Symbols
- `✅` Success
- `❌` Error
- `⚠️` Warning
- `💡` Information
- `🔍` Analysis
- `📊` Statistics
- `📁` Project
- `💾` File operations

### Confidence Levels
- **High**: Definitely unused, no edge cases
- **Medium**: Likely unused, but may have dynamic usage
- **Low**: Possibly unused, needs manual verification

### Symbol Types
- Class, Interface, Struct, Enum
- Method, Property, Field, Event
- Constructor, Destructor
- Delegate

### Accessibility Levels
- Public, Internal, Protected, Private
- Protected Internal, Private Protected

### Exclusion Reasons
- NoReferences, OnlyReflectionUsage
- OnlyDependencyInjection, OnlyInTests
- ConditionalCompilation, ExcludedByPattern
- GeneratedCode