using System.Runtime.CompilerServices;
using SensorIngestion.Application.Abstractions;
using SensorIngestion.Application.Ingestion;
using SensorIngestion.Application.Models;
using Xunit;

namespace SensorIngestion.Tests.Ingestion;

public sealed class ReadingIngestionServiceTests
{
    [Fact]
    public async Task IngestAsync_ShouldRejectInvalidAndKeepFirstDuplicate()
    {
        var lines = new[]
        {
            new ReadingInputLine(1,
                """
                {"deviceId":"PUMP-01","metric":"temperature","ts":"2025-06-01T08:00:00Z","value":81,"seq":1}
                """),

            // Same key, different value: First Wins.
            new ReadingInputLine(2,
                """
                {"deviceId":"PUMP-01","metric":"temperature","ts":"2025-06-01T08:00:00Z","value":95,"seq":1}
                """),

            new ReadingInputLine(3, "{ invalid json"),

            // Timestamp without timezone.
            new ReadingInputLine(4,
                """
                {"deviceId":"PUMP-01","metric":"temperature","ts":"2025-06-01T08:00:05","value":70,"seq":2}
                """)
        };

        var reader = new FakeReadingLineReader(lines);

        var service = new ReadingIngestionService(
            reader,
            new SensorReadingParser());

        var result = await service.IngestAsync(
            "test.jsonl",
            CancellationToken.None);

        Assert.Equal(4, result.TotalLinesRead);
        Assert.Equal(2, result.ParsedReadings);
        Assert.Equal(1, result.DuplicateReadings);
        Assert.Equal(2, result.InvalidRecordsCount);

        var reading = Assert.Single(result.Readings);

        Assert.Equal(81m, reading.Value);
    }

    private sealed class FakeReadingLineReader(
        IReadOnlyList<ReadingInputLine> lines)
        : IReadingLineReader
    {
        public async IAsyncEnumerable<ReadingInputLine> ReadAsync(
            string filePath,
            [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            foreach (var line in lines)
            {
                cancellationToken.ThrowIfCancellationRequested();

                yield return line;

                await Task.Yield();
            }
        }
    }
}