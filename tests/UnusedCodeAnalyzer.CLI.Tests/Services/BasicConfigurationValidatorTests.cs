using Microsoft.Extensions.Logging;
using Moq;
using UnusedCodeAnalyzer.CLI.Services;
using UnusedCodeAnalyzer.Common.Validation;
using UnusedCodeAnalyzer.Core.Models.Configuration;
using Xunit;

namespace UnusedCodeAnalyzer.CLI.Tests.Services;

/// <summary>
/// Basic unit tests for ConfigurationValidator that don't trigger infinite recursion
/// </summary>
public class BasicConfigurationValidatorTests
{
    private readonly Mock<ILogger<ConfigurationValidator>> _loggerMock;
    private readonly ConfigurationValidator _validator;

    public BasicConfigurationValidatorTests()
    {
        _loggerMock = new Mock<ILogger<ConfigurationValidator>>();
        _validator = new ConfigurationValidator(_loggerMock.Object, new ValidationEngine());
    }

    [Fact]
    public void Constructor_WithNullLogger_ThrowsArgumentNullException()
    {
        // Act & Assert
        Assert.Throws<ArgumentNullException>(() =>
            new ConfigurationValidator(null!, new ValidationEngine()));
    }

    [Fact]
    public void Constructor_WithNullValidationEngine_ThrowsArgumentNullException()
    {
        // Act & Assert
        Assert.Throws<ArgumentNullException>(() =>
            new ConfigurationValidator(_loggerMock.Object, null!));
    }

    [Fact]
    public void ValidateFileExists_WithNullPath_ReturnsError()
    {
        // Act
        var result = _validator.ValidateFileExists(null!, "Test File");

        // Assert
        Assert.False(result.IsValid);
        Assert.Contains("cannot be empty", result.ErrorMessage);
    }

    [Fact]
    public void ValidateFileExists_WithEmptyPath_ReturnsError()
    {
        // Act
        var result = _validator.ValidateFileExists("", "Test File");

        // Assert
        Assert.False(result.IsValid);
        Assert.Contains("cannot be empty", result.ErrorMessage);
    }

    [Fact]
    public void ValidateFileExists_WithNonExistentFile_ReturnsError()
    {
        // Arrange
        var nonExistentPath = "/path/to/nonexistent/file.txt";

        // Act
        var result = _validator.ValidateFileExists(nonExistentPath, "Test File");

        // Assert
        Assert.False(result.IsValid);
        Assert.Contains("file not found", result.ErrorMessage);
    }

    [Fact]
    public void ValidateDirectoryExists_WithNullPath_ReturnsError()
    {
        // Act
        var result = _validator.ValidateDirectoryExists(null!, "Test Directory");

        // Assert
        Assert.False(result.IsValid);
        Assert.Contains("cannot be empty", result.ErrorMessage);
    }

    [Fact]
    public void ValidateDirectoryExists_WithEmptyPath_ReturnsError()
    {
        // Act
        var result = _validator.ValidateDirectoryExists("", "Test Directory");

        // Assert
        Assert.False(result.IsValid);
        Assert.Contains("cannot be empty", result.ErrorMessage);
    }

    [Fact]
    public void ValidateDirectoryExists_WithNonExistentDirectory_ReturnsError()
    {
        // Arrange
        var nonExistentPath = "/path/to/nonexistent/directory";

        // Act
        var result = _validator.ValidateDirectoryExists(nonExistentPath, "Test Directory");

        // Assert
        Assert.False(result.IsValid);
        Assert.Contains("directory not found", result.ErrorMessage);
    }

    [Fact]
    public void ValidateDirectoryExists_WithValidDirectory_ReturnsSuccess()
    {
        // Arrange
        var validPath = "/tmp"; // This should exist on most systems

        // Act
        var result = _validator.ValidateDirectoryExists(validPath, "Test Directory");

        // Assert
        if (Directory.Exists(validPath))
        {
            Assert.True(result.IsValid);
        }
        else
        {
            // Fallback if /tmp doesn't exist - try current directory
            result = _validator.ValidateDirectoryExists(".", "Test Directory");
            Assert.True(result.IsValid);
        }
    }

    [Fact]
    public void ValidateArguments_WithNullSolutionPath_ReturnsError()
    {
        // Act
        var result = _validator.ValidateArguments(null!);

        // Assert
        Assert.False(result.IsValid);
        Assert.Contains("Solution path is required", result.Errors);
    }

    [Fact]
    public void ValidateArguments_WithEmptySolutionPath_ReturnsError()
    {
        // Act
        var result = _validator.ValidateArguments("");

        // Assert
        Assert.False(result.IsValid);
        Assert.Contains("Solution path is required", result.Errors);
    }
}