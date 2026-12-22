using SensorIngestion.Application.Abstractions;
using SensorIngestion.Domain.Entities;
using SensorIngestion.Domain.ValueObjects;

namespace SensorIngestion.Application.Ingestion;

public sealed class ReadingIngestionService
{
    private readonly IReadingLineReader _reader;
    private readonly SensorReadingParser _parser;

    public ReadingIngestionService(
        IReadingLineReader reader,
        SensorReadingParser parser)
    {
        _reader = reader;
        _parser = parser;
    }

    public async Task<ReadingIngestionResult> IngestAsync(
        string filePath,
        CancellationToken cancellationToken)
    {
        var readings = new List<SensorReading>();

        var invalidRecords = new List<InvalidReadingRecord>();

        var seenKeys = new HashSet<SensorReadingKey>();

        var totalLines = 0;
        var parsedReadings = 0;
        var duplicateReadings = 0;

        await foreach (var line in _reader.ReadAsync(
            filePath,
            cancellationToken))
        {
            totalLines++;

            if (!_parser.TryParse(
                line.Content,
                out var reading,
                out var error))
            {
                invalidRecords.Add(new InvalidReadingRecord(
                    line.LineNumber,
                    error ?? "Invalid reading."));

                continue;
            }

            parsedReadings++;

            var key = new SensorReadingKey(
                reading!.DeviceId,
                reading.Metric,
                reading.TimestampUtc,
                reading.Sequence);

            // First Wins: the first valid occurrence is retained.
            if (!seenKeys.Add(key))
            {
                duplicateReadings++;
                continue;
            }

            readings.Add(reading);
        }

        // Rule evaluation must use event-time ordering.
        var orderedReadings = readings
            .OrderBy(x => x.TimestampUtc)
            .ThenBy(x => x.Sequence)
            .ThenBy(x => x.DeviceId, StringComparer.Ordinal)
            .ThenBy(x => x.Metric, StringComparer.Ordinal)
            .ToList();

        return new ReadingIngestionResult
        {
            TotalLinesRead = totalLines,
            ParsedReadings = parsedReadings,
            DuplicateReadings = duplicateReadings,
            InvalidRecordsCount = invalidRecords.Count,
            Readings = orderedReadings,
            InvalidRecords = invalidRecords
        };
    }
}