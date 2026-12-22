using SensorIngestion.Domain.Entities;

namespace SensorIngestion.Application.Ingestion;

public sealed class ReadingIngestionResult
{
    public int TotalLinesRead { get; init; }

    public int ParsedReadings { get; init; }

    public int DuplicateReadings { get; init; }

    public int InvalidRecordsCount { get; init; }

    public IReadOnlyList<SensorReading> Readings { get; init; }
        = Array.Empty<SensorReading>();

    public IReadOnlyList<InvalidReadingRecord> InvalidRecords { get; init; }
        = Array.Empty<InvalidReadingRecord>();
}