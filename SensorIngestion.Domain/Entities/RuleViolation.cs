namespace SensorIngestion.Domain.Entities;

public sealed class RuleViolation
{
    private RuleViolation() { }

    public RuleViolation(
        long sensorReadingId,
        string ruleId,
        string ruleName,
        string ruleOperator,
        decimal actualValue,
        string reason,
        DateTimeOffset occurredAtUtc)
    {
        SensorReadingId = sensorReadingId;
        RuleId = ruleId;
        RuleName = ruleName;
        Operator = ruleOperator;
        ActualValue = actualValue;
        Reason = reason;
        OccurredAtUtc = occurredAtUtc.ToUniversalTime();
    }

    public long Id { get; private set; }

    public long SensorReadingId { get; private set; }

    public string RuleId { get; private set; } = null!;

    public string RuleName { get; private set; } = null!;

    public string Operator { get; private set; } = null!;

    public decimal ActualValue { get; private set; }

    public string Reason { get; private set; } = null!;

    public DateTimeOffset OccurredAtUtc { get; private set; }
}