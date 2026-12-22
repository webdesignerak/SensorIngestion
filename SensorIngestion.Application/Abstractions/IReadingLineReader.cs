using SensorIngestion.Application.Models;

namespace SensorIngestion.Application.Abstractions;

public interface IReadingLineReader
{
    IAsyncEnumerable<ReadingInputLine> ReadAsync(
        string filePath,
        CancellationToken cancellationToken);
}