using System.CommandLine.IO;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace UnusedCodeAnalyzer.CLI.Adapters;

/// <summary>
/// Adapts an IStandardStreamWriter to TextWriter interface.
/// </summary>
public class StandardStreamWriterToTextWriterAdapter : TextWriter
{
    private readonly IStandardStreamWriter _writer;

    /// <summary>
    /// Initializes a new instance of the <see cref="StandardStreamWriterToTextWriterAdapter"/> class.
    /// </summary>
    /// <param name="writer">The IStandardStreamWriter to adapt.</param>
    public StandardStreamWriterToTextWriterAdapter(IStandardStreamWriter writer)
    {
        _writer = writer ?? throw new ArgumentNullException(nameof(writer));
    }

    /// <inheritdoc />
    public override Encoding Encoding => Encoding.UTF8;

    /// <inheritdoc />
    public override void Write(char value)
    {
        Write(value.ToString());
    }

    /// <inheritdoc />
    public override void Write(string? value)
    {
        _writer.Write(value);
    }

    /// <inheritdoc />
    public override void WriteLine()
    {
        _writer.Write("\n");
    }

    /// <inheritdoc />
    public override void WriteLine(string? value)
    {
        _writer.Write(value);
        _writer.Write("\n");
    }

    /// <inheritdoc />
    public override Task WriteAsync(char value)
    {
        return WriteAsync(value.ToString());
    }

    /// <inheritdoc />
    public override Task WriteAsync(string? value)
    {
        if (value != null)
        {
            return Task.Run(() => _writer.Write(value));
        }
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public override Task WriteAsync(char[] buffer, int index, int count)
    {
        return WriteAsync(new string(buffer, index, count));
    }

    /// <inheritdoc />
    public override Task WriteLineAsync(char value)
    {
        return WriteLineAsync(value.ToString());
    }

    /// <inheritdoc />
    public override Task WriteLineAsync(string? value)
    {
        _writer.Write(value);
        _writer.Write("\n");
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public override Task WriteLineAsync(StringBuilder value, CancellationToken cancellationToken)
    {
        if (value != null)
        {
            return Task.Run(() =>
            {
                _writer.Write(value.ToString());
                _writer.Write("\n");
            }, cancellationToken);
        }
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public override Task WriteAsync(StringBuilder value, CancellationToken cancellationToken)
    {
        if (value != null)
        {
            return Task.Run(() => _writer.Write(value.ToString()), cancellationToken);
        }
        return Task.CompletedTask;
    }
}