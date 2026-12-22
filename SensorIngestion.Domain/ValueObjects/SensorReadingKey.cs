namespace SensorIngestion.Domain.ValueObjects;

public readonly record struct SensorReadingKey(
    string DeviceId,
    string Metric,
    DateTimeOffset TimestampUtc,
    int Sequence);