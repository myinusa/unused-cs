using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnusedCodeAnalyzer.Common.Validation.Models;

namespace UnusedCodeAnalyzer.Common.Validation;

/// <summary>
/// Validator for SolutionAnalysis entities.
/// </summary>
public class SolutionAnalysisValidator : IValidator<SolutionAnalysis>
{
    public ValidationResult Validate(object instance, ValidationContext context)
    {
        if (instance is SolutionAnalysis entity)
        {
            return Validate(entity, context);
        }

        return ValidationResult.Failure(new[] { new ValidationError("TYPE_MISMATCH", $"Expected SolutionAnalysis, got {instance?.GetType().Name ?? "null"}") });
    }

    public ValidationResult Validate(SolutionAnalysis entity, ValidationContext context)
    {
        var result = new ValidationResult();

        if (string.IsNullOrWhiteSpace(entity.SolutionPath))
        {
            result.AddError("SolutionPath cannot be null or empty");
        }
        else if (!File.Exists(entity.SolutionPath))
        {
            result.AddError($"Solution file does not exist: {entity.SolutionPath}");
        }
        else if (!entity.SolutionPath.EndsWith(".sln", StringComparison.OrdinalIgnoreCase))
        {
            result.AddError("SolutionPath must point to a .sln file");
        }

        if (string.IsNullOrWhiteSpace(entity.SolutionName))
        {
            result.AddError("SolutionName cannot be null or empty");
        }

        if (entity.Projects == null || entity.Projects.Count == 0)
        {
            result.AddError("Solution must contain at least one project");
        }

        if (entity.Configuration == null)
        {
            result.AddError("AnalysisConfiguration cannot be null");
        }

        return result;
    }
}

/// <summary>
/// Validator for ProjectAnalysis entities.
/// </summary>
public class ProjectAnalysisValidator : IValidator<ProjectAnalysis>
{
    public ValidationResult Validate(object instance, ValidationContext context)
    {
        if (instance is ProjectAnalysis entity)
        {
            return Validate(entity, context);
        }

        return ValidationResult.Failure(new[] { new ValidationError("TYPE_MISMATCH", $"Expected ProjectAnalysis, got {instance?.GetType().Name ?? "null"}") });
    }

    public ValidationResult Validate(ProjectAnalysis entity, ValidationContext context)
    {
        var result = new ValidationResult();

        if (string.IsNullOrWhiteSpace(entity.ProjectPath))
        {
            result.AddError("ProjectPath cannot be null or empty");
        }
        else if (!File.Exists(entity.ProjectPath))
        {
            result.AddError($"Project file does not exist: {entity.ProjectPath}");
        }
        else if (!entity.ProjectPath.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase))
        {
            result.AddError("ProjectPath must point to a .csproj file");
        }

        if (string.IsNullOrWhiteSpace(entity.ProjectName))
        {
            result.AddError("ProjectName cannot be null or empty");
        }

        if (string.IsNullOrWhiteSpace(entity.TargetFramework))
        {
            result.AddError("TargetFramework cannot be null or empty");
        }

        if (entity.SourceFiles == null)
        {
            result.AddError("SourceFiles collection cannot be null");
        }

        if (entity.UnusedSymbols == null)
        {
            result.AddError("UnusedSymbols collection cannot be null");
        }

        if (entity.UnusedFiles == null)
        {
            result.AddError("UnusedFiles collection cannot be null");
        }

        return result;
    }
}

/// <summary>
/// Validator for UnusedSymbol entities.
/// </summary>
public class UnusedSymbolValidator : IValidator<UnusedSymbol>
{
    public ValidationResult Validate(object instance, ValidationContext context)
    {
        if (instance is UnusedSymbol entity)
        {
            return Validate(entity, context);
        }

        return ValidationResult.Failure(new[] { new ValidationError("TYPE_MISMATCH", $"Expected UnusedSymbol, got {instance?.GetType().Name ?? "null"}") });
    }

    public ValidationResult Validate(UnusedSymbol entity, ValidationContext context)
    {
        var result = new ValidationResult();

        if (string.IsNullOrWhiteSpace(entity.SymbolName))
        {
            result.AddError("SymbolName cannot be null or empty");
        }

        if (string.IsNullOrWhiteSpace(entity.FullyQualifiedName))
        {
            result.AddError("FullyQualifiedName cannot be null or empty");
        }

        if (string.IsNullOrWhiteSpace(entity.FilePath))
        {
            result.AddError("FilePath cannot be null or empty");
        }
        else if (!File.Exists(entity.FilePath))
        {
            result.AddWarning($"File does not exist: {entity.FilePath}");
        }

        if (entity.LineNumber <= 0)
        {
            result.AddError("LineNumber must be positive");
        }

        if (entity.ColumnNumber < 0)
        {
            result.AddError("ColumnNumber cannot be negative");
        }

        return result;
    }
}

/// <summary>
/// Validator for SourceFileAnalysis entities.
/// </summary>
public class SourceFileAnalysisValidator : IValidator<SourceFileAnalysis>
{
    public ValidationResult Validate(object instance, ValidationContext context)
    {
        if (instance is SourceFileAnalysis entity)
        {
            return Validate(entity, context);
        }

        return ValidationResult.Failure(new[] { new ValidationError("TYPE_MISMATCH", $"Expected SourceFileAnalysis, got {instance?.GetType().Name ?? "null"}") });
    }

    public ValidationResult Validate(SourceFileAnalysis entity, ValidationContext context)
    {
        var result = new ValidationResult();

        if (string.IsNullOrWhiteSpace(entity.FilePath))
        {
            result.AddError("FilePath cannot be null or empty");
        }
        else if (!File.Exists(entity.FilePath))
        {
            result.AddWarning($"File does not exist: {entity.FilePath}");
        }

        if (string.IsNullOrWhiteSpace(entity.RelativePath))
        {
            result.AddError("RelativePath cannot be null or empty");
        }

        if (entity.TotalSymbols < 0)
        {
            result.AddError("TotalSymbols cannot be negative");
        }

        if (entity.UsedSymbols < 0)
        {
            result.AddError("UsedSymbols cannot be negative");
        }

        if (entity.UnusedSymbols < 0)
        {
            result.AddError("UnusedSymbols cannot be negative");
        }

        if (entity.TotalSymbols < entity.UsedSymbols + entity.UnusedSymbols)
        {
            result.AddError("TotalSymbols must be greater than or equal to UsedSymbols + UnusedSymbols");
        }

        return result;
    }
}

/// <summary>
/// Validator for UnusedFile entities.
/// </summary>
public class UnusedFileValidator : IValidator<UnusedFile>
{
    public ValidationResult Validate(object instance, ValidationContext context)
    {
        if (instance is UnusedFile entity)
        {
            return Validate(entity, context);
        }

        return ValidationResult.Failure(new[] { new ValidationError("TYPE_MISMATCH", $"Expected UnusedFile, got {instance?.GetType().Name ?? "null"}") });
    }

    public ValidationResult Validate(UnusedFile entity, ValidationContext context)
    {
        var result = new ValidationResult();

        if (string.IsNullOrWhiteSpace(entity.FilePath))
        {
            result.AddError("FilePath cannot be null or empty");
        }
        else if (!File.Exists(entity.FilePath))
        {
            result.AddWarning($"File does not exist: {entity.FilePath}");
        }
        else if (!entity.FilePath.EndsWith(".cs", StringComparison.OrdinalIgnoreCase))
        {
            result.AddError("FilePath must point to a .cs file");
        }

        if (string.IsNullOrWhiteSpace(entity.RelativePath))
        {
            result.AddError("RelativePath cannot be null or empty");
        }

        if (entity.FileSize <= 0)
        {
            result.AddError("FileSize must be positive");
        }

        if (entity.EstimatedLinesOfCode < 0)
        {
            result.AddError("EstimatedLinesOfCode cannot be negative");
        }

        return result;
    }
}

/// <summary>
/// Validator for AnalysisConfiguration entities.
/// </summary>
public class AnalysisConfigurationValidator : IValidator<AnalysisConfiguration>
{
    public ValidationResult Validate(object instance, ValidationContext context)
    {
        if (instance is AnalysisConfiguration entity)
        {
            return Validate(entity, context);
        }

        return ValidationResult.Failure(new[] { new ValidationError("TYPE_MISMATCH", $"Expected AnalysisConfiguration, got {instance?.GetType().Name ?? "null"}") });
    }

    public ValidationResult Validate(AnalysisConfiguration entity, ValidationContext context)
    {
        var result = new ValidationResult();

        if (entity.IgnoreRules == null)
        {
            result.AddError("IgnoreRules cannot be null");
        }

        if (entity.Options == null)
        {
            result.AddError("AnalysisOptions cannot be null");
        }

        if (entity.Output == null)
        {
            result.AddError("OutputConfiguration cannot be null");
        }

        if (entity.Performance == null)
        {
            result.AddError("PerformanceConfiguration cannot be null");
        }

        return result;
    }

    /// <summary>
    /// Validator for IgnoreConfiguration entities.
    /// </summary>
    public class IgnoreConfigurationValidator : IValidator<IgnoreConfiguration>
    {
        public ValidationResult Validate(object instance, ValidationContext context)
        {
            if (instance is IgnoreConfiguration entity)
            {
                return Validate(entity, context);
            }

            return ValidationResult.Failure(new[] { new ValidationError("TYPE_MISMATCH", $"Expected IgnoreConfiguration, got {instance?.GetType().Name ?? "null"}") });
        }

        public ValidationResult Validate(IgnoreConfiguration entity, ValidationContext context)
        {
            var result = new ValidationResult();

            if (entity.FilePatterns == null)
            {
                result.AddError("FilePatterns cannot be null");
            }

            if (entity.SymbolPatterns == null)
            {
                result.AddError("SymbolPatterns cannot be null");
            }

            if (entity.ProjectPatterns == null)
            {
                result.AddError("ProjectPatterns cannot be null");
            }

            if (entity.ReflectionPatterns == null)
            {
                result.AddError("ReflectionPatterns cannot be null");
            }

            if (entity.AttributePatterns == null)
            {
                result.AddError("AttributePatterns cannot be null");
            }

            return result;
        }
    }
}

/// <summary>
/// Validator for AnalysisStatistics entities.
/// </summary>
public class AnalysisStatisticsValidator : IValidator<AnalysisStatistics>
{
    public ValidationResult Validate(object instance, ValidationContext context)
    {
        if (instance is AnalysisStatistics entity)
        {
            return Validate(entity, context);
        }

        return ValidationResult.Failure(new[] { new ValidationError("TYPE_MISMATCH", $"Expected AnalysisStatistics, got {instance?.GetType().Name ?? "null"}") });
    }

    public ValidationResult Validate(AnalysisStatistics entity, ValidationContext context)
    {
        var result = new ValidationResult();

        if (entity.TotalProjects < 0)
        {
            result.AddError("TotalProjects cannot be negative");
        }

        if (entity.TotalFiles < 0)
        {
            result.AddError("TotalFiles cannot be negative");
        }

        if (entity.TotalSymbols < 0)
        {
            result.AddError("TotalSymbols cannot be negative");
        }

        if (entity.UnusedFiles < 0 || entity.UnusedFiles > entity.TotalFiles)
        {
            result.AddError("UnusedFiles must be between 0 and TotalFiles");
        }

        if (entity.UnusedSymbols < 0 || entity.UnusedSymbols > entity.TotalSymbols)
        {
            result.AddError("UnusedSymbols must be between 0 and TotalSymbols");
        }

        if (entity.ExcludedFiles < 0 || entity.ExcludedFiles > entity.TotalFiles)
        {
            result.AddError("ExcludedFiles must be between 0 and TotalFiles");
        }

        if (entity.ExcludedSymbols < 0 || entity.ExcludedSymbols > entity.TotalSymbols)
        {
            result.AddError("ExcludedSymbols must be between 0 and TotalSymbols");
        }

        return result;
    }
}

/// <summary>
/// Validator for AnalysisWarning entities.
/// </summary>
public class AnalysisWarningValidator : IValidator<AnalysisWarning>
{
    public ValidationResult Validate(object instance, ValidationContext context)
    {
        if (instance is AnalysisWarning entity)
        {
            return Validate(entity, context);
        }

        return ValidationResult.Failure(new[] { new ValidationError("TYPE_MISMATCH", $"Expected AnalysisWarning, got {instance?.GetType().Name ?? "null"}") });
    }

    public ValidationResult Validate(AnalysisWarning entity, ValidationContext context)
    {
        var result = new ValidationResult();

        if (string.IsNullOrWhiteSpace(entity.Code))
        {
            result.AddError("Warning code cannot be null or empty");
        }

        if (string.IsNullOrWhiteSpace(entity.Message))
        {
            result.AddError("Warning message cannot be null or empty");
        }

        return result;
    }
}