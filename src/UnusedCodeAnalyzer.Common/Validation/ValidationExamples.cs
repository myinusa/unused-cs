using System;
using System.Collections.Generic;
using UnusedCodeAnalyzer.Common.Validation.Models;

namespace UnusedCodeAnalyzer.Common.Validation
{
    /// <summary>
    /// Examples and usage patterns for the validation framework
    /// </summary>
    public static class ValidationExamples
    {
        /// <summary>
        /// Example: Validate a complete solution analysis
        /// </summary>
        public static ValidationResult ExampleValidateCompleteSolution()
        {
            var solutionAnalysis = new SolutionAnalysis
            {
                SolutionPath = "/path/to/solution.sln",
                SolutionName = "MySolution",
                AnalysisTime = DateTime.Now,
                AnalysisDuration = TimeSpan.FromMinutes(5),
                Configuration = CreateValidConfiguration(),
                Projects = new List<ProjectAnalysis>
                {
                    CreateValidProjectAnalysis()
                },
                Statistics = CreateValidStatistics(),
                Warnings = new List<AnalysisWarning>()
            };

            return ValidationHelper.ValidateSolutionAnalysis(solutionAnalysis);
        }

        /// <summary>
        /// Example: Validate with invalid data to show error handling
        /// </summary>
        public static ValidationResult ExampleValidateInvalidSolution()
        {
            var solutionAnalysis = new SolutionAnalysis
            {
                SolutionPath = "", // Invalid: empty path
                SolutionName = null, // Invalid: null name
                AnalysisTime = default, // Warning: not set
                AnalysisDuration = TimeSpan.FromMinutes(-1), // Invalid: negative duration
                Configuration = null, // Invalid: null configuration
                Projects = new List<ProjectAnalysis>(), // Warning: empty projects
                Statistics = null, // Invalid: null statistics
                Warnings = null
            };

            return ValidationHelper.ValidateSolutionAnalysis(solutionAnalysis);
        }

        /// <summary>
        /// Example: Validate an unused symbol with detailed context
        /// </summary>
        public static ValidationResult ExampleValidateUnusedSymbol()
        {
            var unusedSymbol = new UnusedSymbol
            {
                SymbolName = "UnusedMethod",
                FullyQualifiedName = "MyNamespace.MyClass.UnusedMethod",
                Kind = SymbolKind.Method,
                Accessibility = Accessibility.Public,
                ContainingType = "MyNamespace.MyClass",
                FilePath = "/path/to/file.cs",
                LineNumber = 25,
                ColumnNumber = 10,
                Attributes = new List<string> { "Obsolete" },
                Reason = SymbolReason.NoReferences,
                Confidence = ConfidenceLevel.High
            };

            return ValidationHelper.ValidateUnusedSymbol(unusedSymbol, "MyProject.UnusedSymbols[0]");
        }

        /// <summary>
        /// Example: Validate file paths with cross-platform support
        /// </summary>
        public static ValidationResult ExampleValidateFilePaths()
        {
            var filePath = "/home/user/project/MyFile.cs";
            var contextPath = "SolutionAnalysis.Projects[0].SourceFiles[0]";

            return ValidationHelper.ValidateFileExists(filePath, new[] { ".cs", ".vb" }, contextPath);
        }

        /// <summary>
        /// Example: Validate a solution file specifically
        /// </summary>
        public static ValidationResult ExampleValidateSolutionFile()
        {
            var solutionPath = "/path/to/MySolution.sln";
            return ValidationHelper.ValidateSolutionFile(solutionPath, "SolutionAnalysis.SolutionPath");
        }

        /// <summary>
        /// Example: Validate configuration with complex patterns
        /// </summary>
        public static ValidationResult ExampleValidateComplexConfiguration()
        {
            var configuration = new AnalysisConfiguration
            {
                IgnoreRules = new IgnoreConfiguration
                {
                    FilePatterns = new List<FilePattern>
                    {
                        new FilePattern
                        {
                            Pattern = "*.generated.cs",
                            Type = PatternType.Glob,
                            Include = false,
                            Description = "Exclude generated files"
                        },
                        new FilePattern
                        {
                            Pattern = "^Test.*\\.cs$",
                            Type = PatternType.Regex,
                            Include = false,
                            Description = "Exclude test files by regex"
                        }
                    },
                    SymbolPatterns = new List<SymbolPattern>
                    {
                        new SymbolPattern
                        {
                            Pattern = "*EventHandler",
                            Type = PatternType.Glob,
                            Include = true,
                            Description = "Include event handlers"
                        }
                    },
                    ProjectPatterns = new List<ProjectPattern>(),
                    ReflectionPatterns = new List<ReflectionPattern>(),
                    AttributePatterns = new List<AttributePattern>()
                },
                Options = new AnalysisOptions
                {
                    IncludePrivateSymbols = false,
                    IncludeTestProjects = false,
                    IncludeGeneratedCode = false,
                    EnableReflectionAnalysis = true,
                    MaxAnalysisDepth = 10,
                    TimeoutPerProject = TimeSpan.FromMinutes(5)
                },
                Output = new OutputConfiguration
                {
                    OutputPath = "/output/report.json",
                    Format = OutputFormat.Json,
                    IncludeStatistics = true,
                    IncludeSourceCode = false,
                    Compression = CompressionLevel.None
                },
                Performance = new PerformanceConfiguration
                {
                    MaxConcurrentProjects = 4,
                    MaxConcurrentFiles = 8,
                    MaxMemoryUsage = 1024 * 1024 * 1024, // 1GB
                    CacheTimeout = TimeSpan.FromMinutes(30),
                    EnableParallelProcessing = true
                }
            };

            return ValidationHelper.ValidateAnalysisConfiguration(configuration, "SolutionAnalysis.Configuration");
        }

        /// <summary>
        /// Example: Get platform-specific information
        /// </summary>
        public static PlatformPathInfo ExampleGetPlatformInfo()
        {
            return ValidationHelper.GetPlatformPathInfo();
        }

        /// <summary>
        /// Example: Normalize paths for cross-platform compatibility
        /// </summary>
        public static string ExampleNormalizePath(string path)
        {
            return ValidationHelper.NormalizePath(path);
        }

        /// <summary>
        /// Example: Cascade validation - validate entire object graph
        /// </summary>
        public static ValidationResult ExampleCascadeValidation()
        {
            // Create a complex nested structure
            var solutionAnalysis = new SolutionAnalysis
            {
                SolutionPath = "/path/to/solution.sln",
                SolutionName = "ComplexSolution",
                AnalysisTime = DateTime.Now,
                AnalysisDuration = TimeSpan.FromMinutes(10),
                Configuration = CreateValidConfiguration(),
                Projects = new List<ProjectAnalysis>
                {
                    new ProjectAnalysis
                    {
                        ProjectPath = "/path/to/project1.csproj",
                        ProjectName = "Project1",
                        TargetFramework = "net6.0",
                        SourceFiles = new List<SourceFileAnalysis>
                        {
                            new SourceFileAnalysis
                            {
                                FilePath = "/path/to/file1.cs",
                                RelativePath = "file1.cs",
                                TotalSymbols = 10,
                                UsedSymbols = 7,
                                UnusedSymbols = 3,
                                UnusedSymbolsList = new List<UnusedSymbol>
                                {
                                    new UnusedSymbol
                                    {
                                        SymbolName = "UnusedMethod1",
                                        FullyQualifiedName = "Project1.Class1.UnusedMethod1",
                                        Kind = SymbolKind.Method,
                                        Accessibility = Accessibility.Private,
                                        FilePath = "/path/to/file1.cs",
                                        LineNumber = 15,
                                        ColumnNumber = 8,
                                        Attributes = new List<string>(),
                                        Reason = SymbolReason.NoReferences,
                                        Confidence = ConfidenceLevel.High
                                    }
                                },
                                IsCompletelyUnused = false,
                                Status = FileAnalysisStatus.PartiallyUsed,
                                Exclusions = new List<string>()
                            }
                        },
                        UnusedSymbols = new List<UnusedSymbol>(),
                        UnusedFiles = new List<UnusedFile>(),
                        Statistics = new ProjectStatistics
                        {
                            TotalFiles = 1,
                            TotalSymbols = 10,
                            UnusedSymbols = 3,
                            AnalysisTime = TimeSpan.FromMinutes(1)
                        },
                        ProjectReferences = new List<string>(),
                        PackageReferences = new List<string>()
                    }
                },
                Statistics = CreateValidStatistics(),
                Warnings = new List<AnalysisWarning>
                {
                    new AnalysisWarning
                    {
                        Code = "WARN001",
                        Message = "Project contains unused symbols that may be safe to remove.",
                        Severity = WarningSeverity.Warning,
                        FilePath = "/path/to/file1.cs",
                        ProjectName = "Project1",
                        Context = new Dictionary<string, object>
                        {
                            { "UnusedSymbolCount", 3 },
                            { "TotalSymbolCount", 10 },
                            { "Recommendation", "Review unused symbols for potential removal" }
                        }
                    }
                }
            };

            return ValidationHelper.ValidateSolutionAnalysis(solutionAnalysis);
        }

        /// <summary>
        /// Example: Handle validation results with detailed error reporting
        /// </summary>
        public static string ExampleHandleValidationResults()
        {
            var result = ExampleValidateInvalidSolution();

            if (result.IsValid)
            {
                return "Validation passed successfully!";
            }

            var errorReport = new System.Text.StringBuilder();
            errorReport.AppendLine($"Validation failed with {result.Errors.Count} error(s):");
            errorReport.AppendLine($"Context: {result.Context}");

            foreach (var error in result.Errors)
            {
                errorReport.AppendLine($"  [{error.Severity}] {error.Code}: {error.Message}");
                if (!string.IsNullOrEmpty(error.PropertyName))
                {
                    errorReport.AppendLine($"    Property: {error.PropertyName}");
                }
                if (error.AttemptedValue != null)
                {
                    errorReport.AppendLine($"    Value: {error.AttemptedValue}");
                }
                if (!string.IsNullOrEmpty(error.Context))
                {
                    errorReport.AppendLine($"    Context: {error.Context}");
                }
                errorReport.AppendLine();
            }

            return errorReport.ToString();
        }

        // Helper methods to create valid test objects
        private static AnalysisConfiguration CreateValidConfiguration()
        {
            return new AnalysisConfiguration
            {
                IgnoreRules = new IgnoreConfiguration
                {
                    FilePatterns = new List<FilePattern>(),
                    SymbolPatterns = new List<SymbolPattern>(),
                    ProjectPatterns = new List<ProjectPattern>(),
                    ReflectionPatterns = new List<ReflectionPattern>(),
                    AttributePatterns = new List<AttributePattern>()
                },
                Options = new AnalysisOptions(),
                Output = new OutputConfiguration(),
                Performance = new PerformanceConfiguration()
            };
        }

        private static ProjectAnalysis CreateValidProjectAnalysis()
        {
            return new ProjectAnalysis
            {
                ProjectPath = "/path/to/project.csproj",
                ProjectName = "TestProject",
                TargetFramework = "net6.0",
                SourceFiles = new List<SourceFileAnalysis>(),
                UnusedSymbols = new List<UnusedSymbol>(),
                UnusedFiles = new List<UnusedFile>(),
                Statistics = new ProjectStatistics(),
                ProjectReferences = new List<string>(),
                PackageReferences = new List<string>()
            };
        }

        private static AnalysisStatistics CreateValidStatistics()
        {
            return new AnalysisStatistics
            {
                TotalProjects = 1,
                TotalFiles = 5,
                TotalSymbols = 100,
                UnusedFiles = 1,
                UnusedSymbols = 10,
                ExcludedFiles = 0,
                ExcludedSymbols = 5,
                TotalAnalysisTime = TimeSpan.FromMinutes(2),
                ProjectAnalysisTimes = new Dictionary<string, TimeSpan>
                {
                    { "TestProject", TimeSpan.FromMinutes(2) }
                },
                Performance = new PerformanceMetrics()
            };
        }
    }
}