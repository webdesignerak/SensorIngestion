using SensorIngestion.Application.Ingestion;

namespace SensorIngestion.Application.Processing;

public sealed class ProcessingReport
{
    public int TotalLinesRead { get; init; }

    public int ParsedReadings { get; init; }

    public int UniqueReadingsProcessed { get; init; }

    public int StoredReadings { get; init; }

    public int NewReadingsInserted { get; init; }

    public int DuplicatesRemoved { get; init; }

    public int InvalidRecordsRejected { get; init; }

    public int RulesLoaded { get; init; }

    public int RuleEvaluationsPerformed { get; init; }

    public int AcceptableReadings { get; init; }

    public int UnacceptableReadings { get; init; }

    public int RuleViolations { get; init; }

    public int AlertsGenerated { get; init; }

    public int AlertsInserted { get; init; }

    public IReadOnlyList<InvalidReadingRecord> InvalidRecords { get; init; }
        = Array.Empty<InvalidReadingRecord>();
}