using SensorIngestion.Domain.Entities;
using SensorIngestion.Domain.Rules;

namespace SensorIngestion.Application.Rules;

public sealed class RuleEngineResult
{
    public IReadOnlyList<ReadingClassificationResult> Classifications
    { get; init; } = Array.Empty<ReadingClassificationResult>();

    public IReadOnlyList<ReadingRuleViolationResult> Violations
    { get; init; } = Array.Empty<ReadingRuleViolationResult>();

    public IReadOnlyList<SensorAlert> Alerts
    { get; init; } = Array.Empty<SensorAlert>();

    public int RuleEvaluationsPerformed { get; init; }
}