# Unused Code & File Reporter

A comprehensive .NET CLI tool that analyzes entire solutions to identify unused code and files with accuracy and safety in mind.

## Overview

The Unused Code & File Reporter is a cross-platform .NET 8 CLI tool that helps developers maintain clean codebases by identifying truly unused code, files, and dependencies. It uses advanced static analysis with MSBuildWorkspace and Roslyn APIs to provide accurate results while maintaining safety through comprehensive detection of dynamic code access patterns.

## Key Features

- **🎯 Comprehensive Analysis**: Analyzes entire .NET solutions across all projects and dependencies
- **🛡️ Safety-First**: Report-only operation that never modifies your code
- **🔍 Smart Detection**: Identifies reflection, dependency injection, and serialization usage to minimize false positives
- **⚡ High Performance**: Advanced caching and parallel processing for large solutions
- **📊 Multiple Formats**: Output results in console, JSON, CSV, XML, and Markdown formats
- **⚙️ Configurable**: Flexible `.unusedignore` file for custom exclusions
- **🌍 Cross-Platform**: Works on Windows, macOS, and Linux

## Quick Start

### Installation

```bash
# Install as a global .NET tool
dotnet tool install --global UnusedCodeAnalyzer

# Install as a local tool for your repository
dotnet new tool-manifest
dotnet tool install UnusedCodeAnalyzer --local
```

### Basic Usage

```bash
# Analyze current directory solution
unused-code analyze

# Analyze specific solution
unused-code analyze MySolution.sln

# Generate JSON report
unused-code analyze MySolution.sln --output json --output-file results.json

# Use custom configuration
unused-code analyze MySolution.sln --config .unusedignore

# Verbose output with progress
unused-code analyze MySolution.sln --verbose --progress
```

## Documentation

- [Architecture](docs/architecture/README.md) - System architecture and design decisions
- [Usage Guide](docs/usage/README.md) - Detailed usage instructions and examples
- [API Reference](docs/api/README.md) - Developer API documentation

## Supported Projects

- ✅ .NET 6+ SDK-style projects
- ✅ C# projects (.csproj)
- ✅ Solutions with multiple project types
- ✅ NuGet package references and project references
- ✅ Cross-platform solutions

## Output Examples

### Console Output
```
Analyzing solution: MySolution.sln (5 projects)...
✅ Analysis completed in 12.3 seconds

📊 Summary:
• Projects analyzed: 5
• Total files scanned: 247
• Unused symbols found: 23
• Unused files found: 3

🔍 Unused Files:
• src/OldUtilities/DeprecatedHelper.cs (2,341 bytes)
• tests/TestLegacyCode.cs (1,890 bytes)
• docs/ObsoleteDocs.md (4,567 bytes)

💡 Unused Symbols:
• Class: OldUtilities.DeprecatedHelper (3 methods, 2 properties)
• Method: ProjectA.ProcessLegacyData() (line 45)
• Property: ProjectB.OutdatedConfig (line 78)
```

### JSON Output
```json
{
  "solutionPath": "MySolution.sln",
  "analysisTime": "2025-10-23T15:30:00Z",
  "analysisDuration": "00:00:12.345",
  "projects": [
    {
      "projectName": "ProjectA",
      "unusedSymbols": 12,
      "unusedFiles": 1,
      "statistics": { /* detailed stats */ }
    }
  ],
  "statistics": {
    "totalProjects": 5,
    "totalFiles": 247,
    "unusedSymbols": 23,
    "unusedFiles": 3
  }
}
```

## Configuration

Create a `.unusedignore` file to customize analysis:

```gitignore
# Exclude generated files
**/*.generated.cs
**/obj/generated/**/*.cs

# Exclude test files
**/*Test.cs
**/*Tests.cs

# Exclude specific namespaces
Namespace:Microsoft.Extensions.*
Namespace:System.*

# Exclude patterns matching reflection usage
Attribute:Newtonsoft.Json.JsonObjectAttribute
Attribute:System.ComponentModel.Composition.ExportAttribute

# Exclude specific files
src/LegacyCode/OldSystem.cs
docs/**/*
```

## Advanced Usage

### Performance Optimization
```bash
# Limit memory usage for large solutions
unused-code analyze LargeSolution.sln --max-memory 2048

# Increase parallelism for faster analysis
unused-code analyze LargeSolution.sln --parallelism 8

# Enable caching for repeated analysis
unused-code analyze LargeSolution.sln --cache
```

### Output Customization
```bash
# Generate multiple output formats
unused-code analyze MySolution.sln --output json,csv,markdown

# Custom output directory
unused-code analyze MySolution.sln --output-dir ./reports

# Include/exclude specific file types
unused-code analyze MySolution.sln --include "*.cs" --exclude "*.Design.cs"
```

## Integration

### CI/CD Pipeline
```yaml
# GitHub Actions example
- name: Analyze unused code
  run: |
    dotnet tool install UnusedCodeAnalyzer
    unused-code analyze . --output json --output-file unused-code-report.json

    # Upload report as artifact
    uses: actions/upload-artifact@v3
    with:
      name: unused-code-report
      path: unused-code-report.json
```

### Pre-commit Hook
```bash
#!/bin/sh
# .git/hooks/pre-commit
unused-code analyze . --output json > unused-code-report.json

if [ -s unused-code-report.json ]; then
  echo "⚠️  Unused code detected. Review unused-code-report.json"
  exit 1
fi
```

## Contributing

We welcome contributions! Please see our [Contributing Guide](CONTRIBUTING.md) for details.

## License

This project is licensed under the MIT License - see the [LICENSE](LICENSE) file for details.

## Support

- 📖 [Documentation](docs/)
- 🐛 [Issue Tracker](https://github.com/your-repo/unused-cs/issues)
- 💬 [Discussions](https://github.com/your-repo/unused-cs/discussions)