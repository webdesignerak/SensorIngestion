using SensorIngestion.Domain.Entities;
using SensorIngestion.Domain.Rules;
using SensorIngestion.Domain.ValueObjects;

namespace SensorIngestion.Application.Rules;

public sealed class RuleEngine
{
    private readonly RuleOperatorRegistry _operatorRegistry;

    public RuleEngine(RuleOperatorRegistry operatorRegistry)
    {
        _operatorRegistry = operatorRegistry;
    }

    public RuleEngineResult Evaluate(
        IReadOnlyCollection<SensorReading> readings,
        IReadOnlyCollection<RuleDefinition> rules,
        DateTimeOffset evaluatedAtUtc)
    {
        var violations = new List<ReadingRuleViolationResult>();

        var alerts = new List<SensorAlert>();

        var unacceptableKeys = new HashSet<SensorReadingKey>();

        var evaluationsPerformed = 0;

        foreach (var rule in rules)
        {
            if (!rule.Enabled)
                continue;

            var applicableReadings = readings
                .Where(r => rule.AppliesTo(r.DeviceId, r.Metric))
                .OrderBy(r => r.TimestampUtc)
                .ThenBy(r => r.Sequence)
                .ToList();

            if (applicableReadings.Count == 0)
                continue;

            var ruleOperator = _operatorRegistry.Get(rule.Operator);

            var result = ruleOperator.Evaluate(
                rule,
                applicableReadings,
                evaluatedAtUtc);

            violations.AddRange(result.Violations);

            alerts.AddRange(result.Alerts);

            unacceptableKeys.UnionWith(
                result.UnacceptableReadingKeys);

            evaluationsPerformed += result.EvaluationsPerformed;
        }

        var classifications = readings
            .Select(reading =>
            {
                var key = new SensorReadingKey(
                    reading.DeviceId,
                    reading.Metric,
                    reading.TimestampUtc,
                    reading.Sequence);

                return new ReadingClassificationResult(
                    key,
                    !unacceptableKeys.Contains(key));
            })
            .ToList();

        return new RuleEngineResult
        {
            Classifications = classifications,
            Violations = violations,
            Alerts = alerts,
            RuleEvaluationsPerformed = evaluationsPerformed
        };
    }
}