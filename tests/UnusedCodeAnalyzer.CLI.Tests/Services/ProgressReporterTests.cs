using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Moq;
using UnusedCodeAnalyzer.CLI.Services;
using UnusedCodeAnalyzer.Core.Interfaces;
using UnusedCodeAnalyzer.Core.Models.Analysis;
using Xunit;

namespace UnusedCodeAnalyzer.CLI.Tests.Services;

/// <summary>
/// Unit tests for ProgressReporter
/// </summary>
public class ProgressReporterTests : IDisposable
{
    private readonly Mock<ILogger<ProgressReporter>> _loggerMock;
    private readonly Mock<IConsoleReporter> _consoleReporterMock;
    private readonly ProgressReporter _progressReporter;

    public ProgressReporterTests()
    {
        _loggerMock = new Mock<ILogger<ProgressReporter>>();
        _consoleReporterMock = new Mock<IConsoleReporter>();
        _progressReporter = new ProgressReporter(_loggerMock.Object, _consoleReporterMock.Object);
    }

    [Fact]
    public async Task ReportProgressAsync_WithValidData_CallsConsoleReporter()
    {
        // Arrange
        var cancellationToken = CancellationToken.None;

        // Act
        await _progressReporter.ReportProgressAsync(
            "Analyzing files", 5, "File1.cs", 100, "Processing", cancellationToken);

        // Assert
        _consoleReporterMock.Verify(x => x.ReportProgressAsync(
            "Analyzing files", 5, "File1.cs", 100, "Processing", cancellationToken), Times.Once);
    }

    [Fact]
    public async Task ReportProgressAsync_WithNullCurrentItem_HandlesGracefully()
    {
        // Arrange
        var cancellationToken = CancellationToken.None;

        // Act & Assert (should not throw)
        await _progressReporter.ReportProgressAsync(
            "Analyzing files", 5, null!, 100, null, cancellationToken);

        _consoleReporterMock.Verify(x => x.ReportProgressAsync(
            "Analyzing files", 5, null!, 100, null, cancellationToken), Times.Once);
    }

    [Fact]
    public void StartProgressSpinner_WithMessage_ReturnsDisposable()
    {
        // Arrange
        var message = "Working...";

        // Act
        using var disposable = _progressReporter.StartProgressSpinner(message);

        // Assert
        Assert.NotNull(disposable);
        // ProgressReporter implements its own spinner, so we verify it was created and disposed properly
        // The fact that we get a disposable and can use it without exceptions is the main test
    }

    [Fact]
    public async Task ReportPhaseStartAsync_WithValidData_CallsConsoleReporter()
    {
        // Arrange
        var phaseName = "File Analysis";
        var totalItems = 50;
        var cancellationToken = CancellationToken.None;

        // Act
        await _progressReporter.ReportPhaseStartAsync(phaseName, totalItems, cancellationToken);

        // Assert
        _consoleReporterMock.Verify(x => x.ReportInfoAsync(
            $"Starting {phaseName} ({totalItems} items)...", cancellationToken), Times.Once);
    }

    [Fact]
    public async Task ReportPhaseCompleteAsync_WithValidData_IncludesPerformanceMetrics()
    {
        // Arrange
        var phaseName = "File Analysis";
        var processedItems = 50;
        var cancellationToken = CancellationToken.None;

        // Act
        await _progressReporter.ReportPhaseCompleteAsync(phaseName, processedItems, cancellationToken);

        // Assert
        _consoleReporterMock.Verify(x => x.ReportInfoAsync(
            It.Is<string>(s => s.Contains($"Completed {phaseName}") && s.Contains($"{processedItems} items processed")),
            cancellationToken), Times.Once);
    }

    [Fact]
    public async Task ReportAnalysisStartAsync_WithValidData_CallsConsoleReporter()
    {
        // Arrange
        var solutionPath = "/path/to/solution.sln";
        var projectCount = 3;
        var cancellationToken = CancellationToken.None;

        // Act
        await _progressReporter.ReportAnalysisStartAsync(solutionPath, projectCount, cancellationToken);

        // Assert
        _consoleReporterMock.Verify(x => x.ReportInfoAsync(
            It.Is<string>(s => s.Contains("Analyzing solution") && s.Contains($"{projectCount} projects")),
            cancellationToken), Times.Once);

        _consoleReporterMock.Verify(x => x.ReportVerboseAsync(
            It.Is<string>(s => s.Contains("Solution path:")),
            cancellationToken), Times.Once);
    }

    [Fact]
    public async Task ReportAnalysisCompleteAsync_WithValidData_IncludesStatistics()
    {
        // Arrange
        var analysis = new SolutionAnalysis();
        var totalTime = TimeSpan.FromSeconds(30);
        var cancellationToken = CancellationToken.None;

        // Act
        await _progressReporter.ReportAnalysisCompleteAsync(analysis, totalTime, cancellationToken);

        // Assert
        _consoleReporterMock.Verify(x => x.ReportInfoAsync(
            It.Is<string>(s => s.Contains("Analysis completed") && s.Contains(totalTime.TotalSeconds.ToString("F1"))),
            cancellationToken), Times.Once);
    }

    [Fact]
    public async Task ReportErrorAsync_WithException_CallsConsoleReporter()
    {
        // Arrange
        var message = "An error occurred";
        var exception = new InvalidOperationException("Test exception");
        var cancellationToken = CancellationToken.None;

        // Act
        await _progressReporter.ReportErrorAsync(message, exception, cancellationToken);

        // Assert
        _consoleReporterMock.Verify(x => x.ReportErrorAsync(message, exception, cancellationToken), Times.Once);
    }

    [Fact]
    public async Task ReportWarningAsync_WithMessage_CallsConsoleReporter()
    {
        // Arrange
        var message = "A warning occurred";
        var cancellationToken = CancellationToken.None;

        // Act
        await _progressReporter.ReportWarningAsync(message, cancellationToken);

        // Assert
        _consoleReporterMock.Verify(x => x.ReportWarningAsync(message, cancellationToken), Times.Once);
    }

    public void Dispose()
    {
        _progressReporter?.Dispose();
    }
}