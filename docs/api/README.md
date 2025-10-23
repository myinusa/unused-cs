# API Reference

This documentation describes the public APIs available for developers who want to integrate the Unused Code & File Reporter into their applications.

## Core Interfaces

### ISolutionAnalyzer

Main interface for analyzing entire solutions.

```csharp
public interface ISolutionAnalyzer
{
    /// <summary>
    /// Analyzes a solution for unused code and files
    /// </summary>
    Task<SolutionAnalysis> AnalyzeSolutionAsync(
        string solutionPath,
        AnalysisConfiguration configuration,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Validates that a solution can be analyzed
    /// </summary>
    Task<SolutionValidationResult> ValidateSolutionAsync(string solutionPath);
}
```

**Usage Example:**
```csharp
var analyzer = serviceProvider.GetService<ISolutionAnalyzer>();
var config = new AnalysisConfiguration { /* configure options */ };

var analysis = await analyzer.AnalyzeSolutionAsync("MySolution.sln", config);
Console.WriteLine($"Found {analysis.Statistics.UnusedSymbols} unused symbols");
```

### IProjectAnalyzer

Interface for analyzing individual projects within a solution.

```csharp
public interface IProjectAnalyzer
{
    /// <summary>
    /// Analyzes a project for unused symbols and files
    /// </summary>
    Task<ProjectAnalysis> AnalyzeProjectAsync(
        Project project,
        AnalysisConfiguration configuration,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Extracts all symbols from a project
    /// </summary>
    Task<IEnumerable<ISymbol>> ExtractSymbolsAsync(
        Project project,
        CancellationToken cancellationToken = default);
}
```

### ISymbolAnalyzer

Interface for analyzing individual symbol usage.

```csharp
public interface ISymbolAnalyzer
{
    /// <summary>
    /// Analyzes a symbol for usage references
    /// </summary>
    Task<SymbolAnalysisResult> AnalyzeSymbolAsync(
        ISymbol symbol,
        Project project,
        AnalysisConfiguration configuration,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Finds all references to a symbol
    /// </summary>
    Task<IEnumerable<ReferenceLocation>> FindReferencesAsync(
        ISymbol symbol,
        Solution solution,
        CancellationToken cancellationToken = default);
}
```

### IConsoleReporter

Interface for console output and progress reporting.

```csharp
public interface IConsoleReporter
{
    /// <summary>
    /// Reports analysis progress
    /// </summary>
    Task ReportProgressAsync(
        string currentStep,
        int totalSteps,
        string currentItem,
        int totalItems,
        string? additionalInfo = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Reports analysis results to console
    /// </summary>
    Task ReportToConsoleAsync(
        SolutionAnalysis analysis,
        OutputConfiguration outputConfiguration,
        CancellationToken cancellationToken = default);
}
```

### ICacheManager

Interface for managing analysis cache.

```csharp
public interface ICacheManager
{
    /// <summary>
    /// Gets a cached value by key
    /// </summary>
    Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default) where T : class;

    /// <summary>
    /// Sets a value in the cache
    /// </summary>
    Task SetAsync<T>(string key, T value, TimeSpan? expiration = null, CancellationToken cancellationToken = default) where T : class;

    /// <summary>
    /// Gets cache statistics
    /// </summary>
    Task<CacheStatistics> GetStatisticsAsync(CancellationToken cancellationToken = default);
}
```

## Data Models

### SolutionAnalysis

Represents the complete analysis results for a solution.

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
}
```

### ProjectAnalysis

Represents analysis results for a single project.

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
}
```

### UnusedSymbol

Represents an unused symbol in the codebase.

```csharp
public class UnusedSymbol
{
    public string SymbolName { get; set; }
    public string FullyQualifiedName { get; set; }
    public SymbolKind Kind { get; set; }
    public Accessibility Accessibility { get; set; }
    public string ContainingType { get; set; }
    public string FilePath { get; set; }
    public int LineNumber { get; set; }
    public int ColumnNumber { get; set; }
    public List<string> Attributes { get; set; }
    public SymbolReason Reason { get; set; }
    public ConfidenceLevel Confidence { get; set; }
}
```

### AnalysisConfiguration

Represents configuration for analysis operations.

```csharp
public class AnalysisConfiguration
{
    public IgnoreConfiguration IgnoreRules { get; set; }
    public AnalysisOptions Options { get; set; }
    public OutputConfiguration Output { get; set; }
    public PerformanceConfiguration Performance { get; set; }
}
```

## Configuration Models

### IgnoreConfiguration

Configuration for ignoring certain files, symbols, or patterns.

```csharp
public class IgnoreConfiguration
{
    public List<FilePattern> FilePatterns { get; set; }
    public List<SymbolPattern> SymbolPatterns { get; set; }
    public List<ProjectPattern> ProjectPatterns { get; set; }
    public List<ReflectionPattern> ReflectionPatterns { get; set; }
    public List<AttributePattern> AttributePatterns { get; set; }
}
```

### AnalysisOptions

Options that control analysis behavior.

```csharp
public class AnalysisOptions
{
    public int MaxProjectsToAnalyze { get; set; } = int.MaxValue;
    public int MaxFileSizeBytes { get; set; } = 1024 * 1024; // 1MB
    public ConfidenceLevel MinConfidenceLevel { get; set; } = ConfidenceLevel.Medium;
    public bool IncludeTestProjects { get; set; } = true;
    public bool AnalyzeGeneratedCode { get; set; } = false;
}
```

### OutputConfiguration

Configuration for output formatting and reporting.

```csharp
public class OutputConfiguration
{
    public List<string> OutputFormats { get; set; } = new() { "Console" };
    public string? OutputPath { get; set; }
    public string? OutputDirectory { get; set; }
    public ConsoleVerbosity Verbosity { get; set; } = ConsoleVerbosity.Normal;
    public bool UseColors { get; set; } = true;
    public bool ShowProgress { get; set; } = true;
}
```

## Enums

### SymbolKind

Types of symbols that can be analyzed.

```csharp
public enum SymbolKind
{
    Class, Interface, Struct, Enum,
    Method, Property, Field, Event,
    Delegate, Constructor, Destructor
}
```

### Accessibility

Accessibility levels for symbols.

```csharp
public enum Accessibility
{
    Public, Internal, Protected,
    Private, ProtectedInternal, PrivateProtected
}
```

### ConfidenceLevel

Confidence levels for unused code detection.

```csharp
public enum ConfidenceLevel
{
    High,    // Definitely unused
    Medium,  // Likely unused
    Low      // Possibly unused
}
```

### SymbolReason

Reasons why a symbol is considered unused.

```csharp
public enum SymbolReason
{
    NoReferences,          // No direct references found
    OnlyReflectionUsage,   // Only referenced through reflection
    OnlyDependencyInjection, // Only used via DI container
    OnlyInTests,           // Only referenced in test projects
    ConditionalCompilation, // Only used in specific build configurations
    ExcludedByPattern,     // Excluded by ignore configuration
    GeneratedCode           // Part of generated code
}
```

## Service Registration

### Dependency Injection Setup

```csharp
public void ConfigureServices(IServiceCollection services)
{
    // Core analysis services
    services.AddScoped<ISolutionAnalyzer, SolutionAnalyzer>();
    services.AddScoped<IProjectAnalyzer, ProjectAnalyzer>();
    services.AddScoped<ISymbolAnalyzer, SymbolAnalyzer>();
    services.AddScoped<IFileAnalyzer, FileAnalyzer>();

    // Configuration services
    services.AddScoped<IConfigurationLoader, ConfigurationLoader>();
    services.AddScoped<IIgnoreRuleEngine, IgnoreRuleEngine>();

    // Reporting services
    services.AddScoped<IConsoleReporter, ConsoleReporter>();
    services.AddScoped<IProgressReporter, ProgressReporter>();

    // Caching services
    services.AddScoped<ICacheManager, CacheManager>();
    services.AddScoped<IReferenceCache, ReferenceCache>();

    // Validation services
    services.AddScoped<ConfigurationValidator>();

    // Error handling
    services.AddScoped<ErrorRecoveryManager>();
}
```

## Custom Extensions

### Custom Analyzers

Implement custom analyzers by extending the base classes:

```csharp
public class CustomSymbolAnalyzer : SymbolAnalyzerBase
{
    public override async Task<SymbolAnalysisResult> AnalyzeSymbolAsync(
        ISymbol symbol,
        Project project,
        AnalysisConfiguration configuration,
        CancellationToken cancellationToken = default)
    {
        // Custom analysis logic
        var result = await base.AnalyzeSymbolAsync(symbol, project, configuration, cancellationToken);

        // Add custom processing
        if (IsSpecialSymbol(symbol))
        {
            result.IsUnused = false;
            result.Reason = SymbolReason.CustomRule;
        }

        return result;
    }

    private bool IsSpecialSymbol(ISymbol symbol)
    {
        // Custom logic to identify special symbols
        return symbol.HasAttribute("CustomAttribute");
    }
}
```

### Custom Report Generators

```csharp
public class CustomReportGenerator : IReportGenerator
{
    public async Task GenerateReportAsync(
        SolutionAnalysis analysis,
        Stream outputStream,
        CancellationToken cancellationToken = default)
    {
        using var writer = new StreamWriter(outputStream);

        // Custom report format
        await writer.WriteLineAsync("# Custom Analysis Report");
        await writer.WriteLineAsync($"Generated: {DateTime.UtcNow}");

        foreach (var project in analysis.Projects)
        {
            await writer.WriteLineAsync($"## {project.ProjectName}");
            await writer.WriteLineAsync($"Unused symbols: {project.UnusedSymbols.Count}");
            // ... custom formatting
        }
    }

    public string Format => "custom";
    public string Description => "Custom report format";
}
```

### Custom Validation Rules

```csharp
public class CustomValidationRule : IValidationRule<AnalysisConfiguration>
{
    public ValidationResult Validate(AnalysisConfiguration configuration)
    {
        var errors = new List<string>();
        var warnings = new List<string>();

        // Custom validation logic
        if (configuration.Options.MaxFileSizeBytes > 10 * 1024 * 1024)
        {
            warnings.Add("Large file size limit may impact performance");
        }

        return new ValidationResult
        {
            IsValid = errors.Count == 0,
            Errors = errors.Select(e => new ValidationError(e)),
            Warnings = warnings.Select(w => new ValidationError(w))
        };
    }
}
```

## Error Handling

### User-Friendly Exceptions

```csharp
try
{
    var analysis = await analyzer.AnalyzeSolutionAsync(solutionPath, config);
}
catch (SolutionException ex)
{
    Console.WriteLine($"❌ {ex.UserFriendlyMessage}");
    Console.WriteLine($"Code: {ex.ErrorCode}");

    foreach (var suggestion in ex.SuggestedActions)
    {
        Console.WriteLine($"💡 {suggestion}");
    }
}
catch (ConfigurationException ex)
{
    Console.WriteLine($"⚠️ Configuration error: {ex.UserFriendlyMessage}");
}
```

### Error Recovery

```csharp
var recoveryManager = serviceProvider.GetService<ErrorRecoveryManager>();
var context = new RecoveryContext
{
    Operation = "AnalyzeSolution",
    FilePath = solutionPath
};

var result = await recoveryManager.ExecuteWithRecoveryAsync(
    async () => await analyzer.AnalyzeSolutionAsync(solutionPath, config),
    context,
    maxAttempts: 3);
```

## Performance Monitoring

### Cache Statistics

```csharp
var cacheManager = serviceProvider.GetService<ICacheManager>();
var stats = await cacheManager.GetStatisticsAsync();

Console.WriteLine($"Cache hit ratio: {stats.HitRatio:P2}");
Console.WriteLine($"Total entries: {stats.TotalEntries}");
Console.WriteLine($"Memory usage: {stats.MemoryUsageBytes / 1024 / 1024:F1} MB");
```

### Performance Metrics

```csharp
public class PerformanceTracker
{
    private readonly Stopwatch _stopwatch = new();

    public IDisposable TrackOperation(string operationName)
    {
        _stopwatch.Restart();
        Console.WriteLine($"🔍 Starting: {operationName}");

        return new OperationTracker(_stopwatch, operationName);
    }

    private class OperationTracker : IDisposable
    {
        private readonly Stopwatch _stopwatch;
        private readonly string _operationName;

        public OperationTracker(Stopwatch stopwatch, string operationName)
        {
            _stopwatch = stopwatch;
            _operationName = operationName;
        }

        public void Dispose()
        {
            _stopwatch.Stop();
            Console.WriteLine($"✅ Completed: {_operationName} in {_stopwatch.Elapsed.TotalSeconds:F1}s");
        }
    }
}
```

## Integration Examples

### Console Application

```csharp
class Program
{
    static async Task Main(string[] args)
    {
        var services = ConfigureServices();
        var analyzer = services.GetRequiredService<ISolutionAnalyzer>();

        var config = CreateConfiguration(args);
        var solutionPath = args[0];

        try
        {
            var analysis = await analyzer.AnalyzeSolutionAsync(solutionPath, config);
            await DisplayResults(analysis);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error: {ErrorMessageFormatter.FormatException(ex)}");
            Environment.ExitCode = 1;
        }
    }
}
```

### Web API Integration

```csharp
[ApiController]
[Route("api/[controller]")]
public class AnalysisController : ControllerBase
{
    private readonly ISolutionAnalyzer _analyzer;

    [HttpPost("analyze")]
    public async Task<ActionResult<SolutionAnalysis>> AnalyzeSolution([FromBody] AnalysisRequest request)
    {
        try
        {
            var config = CreateConfiguration(request);
            var analysis = await _analyzer.AnalyzeSolutionAsync(request.SolutionPath, config);
            return Ok(analysis);
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }
}
```

### Background Service

```csharp
public class AnalysisBackgroundService : BackgroundService
{
    private readonly ISolutionAnalyzer _analyzer;
    private readonly ILogger<AnalysisBackgroundService> _logger;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var config = CreateConfiguration();
                var analysis = await _analyzer.AnalyzeSolutionAsync("MySolution.sln", config, stoppingToken);

                _logger.LogInformation("Analysis completed: {UnusedSymbols} unused symbols found",
                    analysis.Statistics.UnusedSymbols);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Analysis failed");
            }

            await Task.Delay(TimeSpan.FromHours(1), stoppingToken);
        }
    }
}
```

## Version Compatibility

This API is designed for .NET 8 and later. The following dependencies are required:

- Microsoft.CodeAnalysis (4.8.0+)
- Microsoft.Build (17.8.3+)
- Microsoft.Extensions.DependencyInjection (8.0.0+)
- Microsoft.Extensions.Logging (8.0.0+)
- System.CommandLine (2.0.0+)
- System.Text.Json (8.0.0+)

## Thread Safety

All public APIs are thread-safe. Services can be registered as singletons or scoped depending on your application requirements. The caching system is designed for concurrent access and includes appropriate synchronization mechanisms.