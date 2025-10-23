# Dependency Injection Configuration

This directory contains the dependency injection configuration for the Unused Code Analyzer CLI application.

## Files

### ServiceCollectionExtensions.cs
Main extension methods for configuring DI:
- `AddUnusedCodeAnalyzer(IServiceCollection, IConfiguration)` - Configures all services with configuration binding
- `AddUnusedCodeAnalyzerCore(IServiceCollection)` - Configures core services without configuration binding
- `ConfigureUnusedCodeAnalyzerOptions(IServiceCollection, IConfiguration)` - Configures options separately

### PlaceholderImplementations.cs
Temporary placeholder implementations for interfaces that will be implemented in later tasks. These throw `NotImplementedException` and are marked with auto-generated comments to indicate they should be replaced.

### PlaceholderTypes.cs
Temporary placeholder types for models and result types that will be defined in the Core project. These include:
- `SymbolUsageResult`
- `AnalysisProgress`
- `ConsoleOutputOptions`
- `ConfigurationValidationResult`
- `ReportGenerationResult`
- `ReferenceLocation`
- `OutputVerbosity` enum

### DIConfigurationTest.cs
Test utilities for validating the DI configuration:
- `ValidateDIConfiguration()` - Tests that all services can be resolved
- `GetConfiguredServices()` - Returns configured services and their lifetimes
- `GetMissingImplementations()` - Identifies any missing interface implementations

## Service Lifetimes

### Singleton Services
- `IWorkspaceLoader` - Manages heavy MSBuild workspace resources
- `IConfigurationLoader` - Caches configuration for performance
- `IIgnoreRuleEngine` - Stateless rule evaluation engine
- `ICacheManager` - Consistent cache management across operations
- `IPerformanceMonitor` - Consistent performance monitoring

### Scoped Services
- `ISolutionAnalyzer` - Per analysis operation
- `IProjectAnalyzer` - Per project analysis operation
- `ISymbolAnalyzer` - Per symbol analysis operation
- `IFileAnalyzer` - Per file analysis operation
- `IReportGenerator` - Per reporting operation
- `IConsoleReporter` - Per console output operation

## Usage

In the CLI application's Program.cs:

```csharp
var builder = Host.CreateDefaultBuilder(args)
    .UseSerilog()
    .ConfigureServices((context, services) =>
    {
        // Configure all Unused Code Analyzer services
        services.AddUnusedCodeAnalyzer(context.Configuration);
    });
```

Or for core services only:

```csharp
services.AddUnusedCodeAnalyzerCore();
services.ConfigureUnusedCodeAnalyzerOptions(configuration);
```

## Configuration

The DI configuration supports binding from the standard .NET configuration system. The following configuration sections are supported:

- `AnalysisConfiguration` - Root configuration
- `IgnoreRules` - Ignore pattern configuration
- `Options` - Analysis options
- `Output` - Output configuration
- `Performance` - Performance settings

## Implementation Status

This DI configuration is ready to receive implementations for all core services. The placeholder implementations and types will be replaced as the actual implementations are completed in subsequent tasks.

The configuration follows .NET DI best practices:
- Proper service lifetime management
- Configuration binding support
- Logging integration
- Extension method pattern for easy configuration
- Separation of concerns between core services and options

## Testing

Use the `DIConfigurationTest` class to validate the configuration:

```csharp
// Validate that all services can be resolved
bool isValid = DIConfigurationTest.ValidateDIConfiguration();

// Get configured services
var services = DIConfigurationTest.GetConfiguredServices();

// Check for missing implementations
var missing = DIConfigurationTest.GetMissingImplementations();
```