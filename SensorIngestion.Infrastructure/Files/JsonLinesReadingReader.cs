using System.Runtime.CompilerServices;
using System.Text;
using SensorIngestion.Application.Abstractions;
using SensorIngestion.Application.Models;

namespace SensorIngestion.Infrastructure.Files;

public sealed class JsonLinesReadingReader : IReadingLineReader
{
    public async IAsyncEnumerable<ReadingInputLine> ReadAsync(
        string filePath,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException(
                "Readings file was not found.",
                filePath);
        }

        await using var stream = new FileStream(
            filePath,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            bufferSize: 4096,
            FileOptions.Asynchronous | FileOptions.SequentialScan);

        using var reader = new StreamReader(
            stream,
            Encoding.UTF8,
            detectEncodingFromByteOrderMarks: true);

        long lineNumber = 0;

        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var line = await reader.ReadLineAsync(cancellationToken);

            if (line is null)
                break;

            lineNumber++;

            yield return new ReadingInputLine(
                lineNumber,
                line);
        }
    }
}