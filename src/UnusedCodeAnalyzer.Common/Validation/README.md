# Validation Framework for Unused Code Analyzer

This validation framework provides comprehensive validation capabilities for all data models defined in the Unused Code Analyzer system, ensuring data integrity, business rule compliance, and cross-platform compatibility.

## Overview

The validation framework implements all validation rules specified in `data-model.md` and provides:

- **Model-specific validation** for all data entities
- **Cascade validation** for entire object graphs
- **Cross-platform path validation** with proper handling of Windows/Linux/macOS differences
- **Custom validation attributes** for common validation scenarios
- **Comprehensive error reporting** with detailed context and severity levels
- **High performance** validation for large solution analysis

## Core Components

### 1. Validation Engine (`ValidationEngine.cs`)

The main validation engine that orchestrates all validation operations:

```csharp
var engine = new ValidationEngine();
var result = engine.Validate(solutionAnalysis);
if (!result.IsValid)
{
    foreach (var error in result.Errors)
    {
        Console.WriteLine($"[{error.Severity}] {error.Code}: {error.Message}");
    }
}
```

### 2. Validation Results (`ValidationResult.cs`, `ValidationError.cs`)

Comprehensive result reporting with context and severity information:

```csharp
public class ValidationResult
{
    public bool IsValid { get; }
    public IReadOnlyList<ValidationError> Errors { get; }
    public string Context { get; }
}

public class ValidationError
{
    public string Code { get; }
    public string Message { get; }
    public string PropertyName { get; }
    public ValidationSeverity Severity { get; }
    public string Context { get; }
}
```

### 3. Validation Attributes (`Attributes/`)

Custom attributes for declarative validation:

- `RequiredAttribute` - Validates required fields
- `FileExistsAttribute` - Validates file existence and extensions
- `ValidCSharpIdentifierAttribute` - Validates C# identifier format
- `ValidDotNetFrameworkAttribute` - Validates .NET framework identifiers
- `NonNegativeAttribute` - Validates non-negative numeric values
- `PositiveAttribute` - Validates positive numeric values
- `ValidEnumAttribute` - Validates enum values

### 4. Model Validators (`Validators/`)

Specialized validators for each data model:

- `SolutionAnalysisValidator` - Validates solution-level data
- `ProjectAnalysisValidator` - Validates project-level data
- `UnusedSymbolValidator` - Validates unused symbol information
- `SourceFileAnalysisValidator` - Validates source file analysis
- `UnusedFileValidator` - Validates unused file information
- `AnalysisConfigurationValidator` - Validates configuration data
- `AnalysisStatisticsValidator` - Validates statistics data
- `AnalysisWarningValidator` - Validates warning information

### 5. Cross-Platform Support (`ValidationHelper.cs`)

Helper methods for cross-platform validation:

```csharp
// Validate file existence with cross-platform path normalization
var result = ValidationHelper.ValidateFileExists(filePath, new[] { ".cs", ".vbproj" });

// Validate solution files specifically
var result = ValidationHelper.ValidateSolutionFile(solutionPath);

// Get platform-specific information
var platformInfo = ValidationHelper.GetPlatformPathInfo();

// Normalize paths for current platform
var normalizedPath = ValidationHelper.NormalizePath(path);
```

## Usage Examples

### Basic Validation

```csharp
// Validate a complete solution analysis
var result = ValidationHelper.ValidateSolutionAnalysis(solutionAnalysis);
if (!result.IsValid)
{
    Console.WriteLine($"Validation failed: {result.Errors.Count} errors");
}
```

### Cascade Validation

```csharp
// Validate entire object graph with cascade validation
var engine = new ValidationEngine(new ValidationOptions
{
    EnableCascadeValidation = true,
    MaxDepth = 15,
    MinimumSeverity = ValidationSeverity.Warning
});

var result = engine.Validate(solutionAnalysis);
```

### Custom Validation Context

```csharp
// Validate with custom context path for better error reporting
var result = ValidationHelper.ValidateUnusedSymbol(
    unusedSymbol,
    "SolutionAnalysis.Projects[0].UnusedSymbols[5]");
```

### Error Handling

```csharp
var result = ValidationHelper.ValidateSolutionAnalysis(solutionAnalysis);

if (!result.IsValid)
{
    var errorReport = new StringBuilder();
    errorReport.AppendLine($"Validation failed in context: {result.Context}");

    foreach (var error in result.Errors)
    {
        errorReport.AppendLine($"  [{error.Severity}] {error.Code}: {error.Message}");
        if (!string.IsNullOrEmpty(error.PropertyName))
        {
            errorReport.AppendLine($"    Property: {error.PropertyName}");
        }
        if (!string.IsNullOrEmpty(error.Context))
        {
            errorReport.AppendLine($"    Context: {error.Context}");
        }
    }

    Console.WriteLine(errorReport.ToString());
}
```

## Validation Rules Implemented

### SolutionAnalysis Validation
- SolutionPath must exist and be a valid .sln file
- SolutionName must be non-empty
- Projects list must not be empty
- Configuration and Statistics must be valid
- AnalysisDuration must be non-negative and reasonable
- Business rules for project locations relative to solution

### ProjectAnalysis Validation
- ProjectPath must exist and be a valid project file
- ProjectName must be non-empty
- TargetFramework must be valid .NET framework identifier
- SourceFiles must not be empty for projects with .cs files
- All collections must be non-null
- Business rules for project consistency

### UnusedSymbol Validation
- SymbolName and FullyQualifiedName must be valid C# identifiers
- FilePath must exist within project
- LineNumber and ColumnNumber must be positive and reasonable
- Kind, Accessibility, Reason, and Confidence must be valid enum values
- Business rules for symbol relationships

### SourceFileAnalysis Validation
- FilePath must exist and be relative to project
- Symbol counts must be non-negative and consistent
- Status must be consistent with symbol usage
- Business rules for file analysis completeness

### UnusedFile Validation
- FilePath must exist and be a .cs file
- FileSize and EstimatedLinesOfCode must be reasonable
- Category and ExclusionReason must be consistent
- Business rules for file categorization

### Configuration Validation
- All nested configurations must be valid
- Pattern validation for ignore rules
- No conflicting patterns allowed
- Options consistency validation

### Statistics Validation
- All counts must be non-negative
- Logical relationships between counts
- Analysis times must be consistent
- Project analysis times must sum correctly

## Cross-Platform Features

### Path Normalization
- Automatic path normalization for current platform
- Support for Windows (`\`) and Unix (`/`) path separators
- Handling of relative and absolute paths

### File System Validation
- Cross-platform file existence checking
- Permission validation
- Accessibility testing
- Extension validation

### Platform Information
```csharp
var platformInfo = ValidationHelper.GetPlatformPathInfo();
Console.WriteLine($"Running on: {platformInfo.GetPlatformName()}");
Console.WriteLine($"Directory separator: {platformInfo.DirectorySeparatorChar}");
```

## Performance Considerations

- **Lazy validation**: Only validate what's requested
- **Cascade depth limiting**: Prevent infinite recursion
- **Efficient reflection**: Cached property and attribute lookups
- **Parallel validation**: Support for concurrent validation (configurable)
- **Memory efficient**: Stream-based validation for large datasets

## Error Codes

All validation errors use standardized error codes:

- `VAL001-VAL099`: Core validation framework errors
- `VAL100-VAL199`: Data model validation errors
- `VAL200-VAL299`: Business rule validation errors

## Extensibility

### Custom Validators
```csharp
public class CustomValidator : IValidator<MyModel>
{
    public ValidationResult Validate(MyModel instance, ValidationContext context)
    {
        // Custom validation logic
        return ValidationResult.Success();
    }
}

// Register with the engine
engine.RegisterValidator<MyModel>(new CustomValidator());
```

### Custom Attributes
```csharp
[AttributeUsage(AttributeTargets.Property)]
public class CustomValidationAttribute : ValidationAttribute
{
    protected override ValidationResult IsValid(object value, ValidationContext context)
    {
        // Custom attribute validation logic
        return ValidationResult.Success();
    }
}
```

## Testing and Examples

See `ValidationExamples.cs` for comprehensive usage examples and test scenarios. The examples demonstrate:

- Complete solution validation
- Invalid data handling
- Cross-platform path validation
- Complex configuration validation
- Cascade validation of object graphs
- Error reporting and handling

## Integration with Analysis Pipeline

The validation framework integrates seamlessly with the unused code analysis pipeline:

1. **Pre-analysis validation**: Validate configuration and input paths
2. **During analysis**: Real-time validation of intermediate results
3. **Post-analysis validation**: Comprehensive validation of final results
4. **Error reporting**: Integration with analysis warning system

This ensures data integrity throughout the analysis process while maintaining high performance for large-scale solution analysis.