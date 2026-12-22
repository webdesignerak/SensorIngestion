namespace SensorIngestion.Domain.Entities;

public sealed class ReadingEvaluation
{
    private ReadingEvaluation() { }

    public ReadingEvaluation(
        long sensorReadingId,
        bool isAcceptable,
        DateTimeOffset evaluatedAtUtc)
    {
        SensorReadingId = sensorReadingId;
        IsAcceptable = isAcceptable;
        EvaluatedAtUtc = evaluatedAtUtc.ToUniversalTime();
    }

    public long Id { get; private set; }

    public long SensorReadingId { get; private set; }

    public bool IsAcceptable { get; private set; }

    public DateTimeOffset EvaluatedAtUtc { get; private set; }
}