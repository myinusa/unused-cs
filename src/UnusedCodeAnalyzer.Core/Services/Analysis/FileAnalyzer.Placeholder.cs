using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.CodeAnalysis;
using UnusedCodeAnalyzer.Core.Interfaces;
using UnusedCodeAnalyzer.Core.Models.Analysis;
using UnusedCodeAnalyzer.Core.Models.Configuration;
using UnusedCodeAnalyzer.Core.Models.Enums;

namespace UnusedCodeAnalyzer.Core.Services.Analysis;

/// <summary>
/// Minimal placeholder implementation of <see cref="IFileAnalyzer"/>.
/// </summary>
public sealed class FileAnalyzer : IFileAnalyzer
{
    public Task<SourceFileAnalysis> AnalyzeFileAsync(
        Document document,
        ProjectAnalysis projectAnalysis,
        AnalysisConfiguration configuration,
        CancellationToken cancellationToken = default)
    {
        var analysis = new SourceFileAnalysis
        {
            FilePath = document.FilePath ?? string.Empty,
            RelativePath = document.FilePath ?? string.Empty,
            Status = FileAnalysisStatus.Pending,
            TotalSymbols = 0,
            UsedSymbols = 0,
            UnusedSymbols = 0,
            IsCompletelyUnused = false,
            UnusedSymbolsList = new List<UnusedSymbol>()
        };

        return Task.FromResult(analysis);
    }

    public Task<UnusedFile?> DetermineIfUnusedFileAsync(
        Document document,
        SourceFileAnalysis fileAnalysis,
        AnalysisConfiguration configuration,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult<UnusedFile?>(null);
    }

    public (bool ShouldExclude, ExclusionReason Reason) ShouldExcludeFile(
        Document document,
        AnalysisConfiguration configuration)
    {
        return (false, ExclusionReason.NotExcluded);
    }

    public Task<FileCategory> CategorizeFileAsync(
        Document document,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(FileCategory.Code);
    }

    public Task<FileStatistics> GetFileStatisticsAsync(
        Document document,
        CancellationToken cancellationToken = default)
    {
        var statistics = new FileStatistics
        {
            LineCount = 0,
            CharacterCount = 0,
            SymbolCount = 0,
            FileSizeBytes = 0,
            FileExtension = Path.GetExtension(document.FilePath ?? string.Empty),
            LastModified = DateTime.UtcNow,
            IsGenerated = false,
            IsTestFile = false,
            ComplexityScore = 0
        };

        return Task.FromResult(statistics);
    }

    public Task<IEnumerable<ISymbol>> ExtractSymbolsFromFileAsync(
        Document document,
        CancellationToken cancellationToken = default)
    {
        IEnumerable<ISymbol> symbols = Array.Empty<ISymbol>();
        return Task.FromResult(symbols);
    }

    public Task<int> EstimateAnalysisComplexityAsync(
        Document document,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(0);
    }
}
