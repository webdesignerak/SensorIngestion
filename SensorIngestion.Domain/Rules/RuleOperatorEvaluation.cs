using SensorIngestion.Domain.Entities;
using SensorIngestion.Domain.ValueObjects;

namespace SensorIngestion.Domain.Rules;

public sealed class RuleOperatorEvaluation
{
    public IReadOnlyCollection<ReadingRuleViolationResult> Violations
    { get; init; } = Array.Empty<ReadingRuleViolationResult>();

    public IReadOnlyCollection<SensorAlert> Alerts
    { get; init; } = Array.Empty<SensorAlert>();

    public IReadOnlySet<SensorReadingKey> UnacceptableReadingKeys
    { get; init; } = new HashSet<SensorReadingKey>();

    public int EvaluationsPerformed { get; init; }
}