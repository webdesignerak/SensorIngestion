namespace SensorIngestion.Domain.Entities;

public sealed class SensorAlert
{
    private SensorAlert() { }

    public SensorAlert(
        string ruleId,
        string ruleName,
        string deviceId,
        string metric,
        DateTimeOffset startTsUtc,
        DateTimeOffset endTsUtc,
        decimal peakValue,
        DateTimeOffset createdAtUtc)
    {
        if (endTsUtc < startTsUtc)
            throw new ArgumentException("Alert end cannot be before start.");

        RuleId = ruleId;
        RuleName = ruleName;
        DeviceId = deviceId;
        Metric = metric;
        StartTsUtc = startTsUtc.ToUniversalTime();
        EndTsUtc = endTsUtc.ToUniversalTime();
        PeakValue = peakValue;
        CreatedAtUtc = createdAtUtc.ToUniversalTime();
    }

    public long Id { get; private set; }

    public string RuleId { get; private set; } = null!;

    public string RuleName { get; private set; } = null!;

    public string DeviceId { get; private set; } = null!;

    public string Metric { get; private set; } = null!;

    public DateTimeOffset StartTsUtc { get; private set; }

    public DateTimeOffset EndTsUtc { get; private set; }

    public decimal PeakValue { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }
}