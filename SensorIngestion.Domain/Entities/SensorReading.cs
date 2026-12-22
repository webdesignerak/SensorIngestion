namespace SensorIngestion.Domain.Entities;

public sealed class SensorReading
{
    private SensorReading() { }

    public SensorReading(
        string deviceId,
        string metric,
        DateTimeOffset timestampUtc,
        decimal value,
        int sequence)
    {
        if (string.IsNullOrWhiteSpace(deviceId))
            throw new ArgumentException("DeviceId is required.", nameof(deviceId));

        if (string.IsNullOrWhiteSpace(metric))
            throw new ArgumentException("Metric is required.", nameof(metric));

        DeviceId = deviceId.Trim();
        Metric = metric.Trim();
        TimestampUtc = timestampUtc.ToUniversalTime();
        Value = value;
        Sequence = sequence;
    }

    public long Id { get; private set; }

    public string DeviceId { get; private set; } = null!;

    public string Metric { get; private set; } = null!;

    public DateTimeOffset TimestampUtc { get; private set; }

    public decimal Value { get; private set; }

    public int Sequence { get; private set; }
}