using System.CommandLine.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace UnusedCodeAnalyzer.CLI.Extensions;

/// <summary>
/// Extension methods for IStandardStreamWriter to provide missing functionality.
/// </summary>
public static class StandardStreamWriterExtensions
{
    /// <summary>
    /// Asynchronously writes a line of text to the stream writer.
    /// </summary>
    /// <param name="writer">The stream writer.</param>
    /// <param name="value">The value to write.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task that represents the asynchronous write operation.</returns>
    public static Task WriteLineAsync(
        this IStandardStreamWriter writer,
        string? value,
        CancellationToken cancellationToken = default)
    {
        if (writer == null)
            throw new ArgumentNullException(nameof(writer));

        return Task.Run(() =>
        {
            cancellationToken.ThrowIfCancellationRequested();
            writer.Write(value);
            writer.Write("\n");
        }, cancellationToken);
    }

    /// <summary>
    /// Asynchronously writes a line of text to the stream writer.
    /// </summary>
    /// <param name="writer">The stream writer.</param>
    /// <param name="value">The value to write.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task that represents the asynchronous write operation.</returns>
    public static Task WriteLineAsync(
        this IStandardStreamWriter writer,
        StringBuilder value,
        CancellationToken cancellationToken = default)
    {
        if (writer == null)
            throw new ArgumentNullException(nameof(writer));

        return writer.WriteLineAsync(value?.ToString(), cancellationToken);
    }
}