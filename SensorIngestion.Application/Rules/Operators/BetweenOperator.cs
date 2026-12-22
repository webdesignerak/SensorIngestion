using System.Globalization;
using SensorIngestion.Domain.Entities;
using SensorIngestion.Domain.Rules;
using SensorIngestion.Domain.ValueObjects;

namespace SensorIngestion.Application.Rules.Operators;

public sealed class BetweenOperator : IRuleOperator
{
    public string Name => "Between";

    public RuleOperatorEvaluation Evaluate(
        RuleDefinition rule,
        IReadOnlyList<SensorReading> readings,
        DateTimeOffset evaluatedAtUtc)
    {
        var minValue = RuleParameterReader.GetRequiredDecimal(
            rule, "minValue");

        var maxValue = RuleParameterReader.GetRequiredDecimal(
            rule, "maxValue");

        if (minValue > maxValue)
        {
            throw new InvalidOperationException(
                $"minValue cannot be greater than maxValue in rule '{rule.Id}'.");
        }

        var violations = new List<ReadingRuleViolationResult>();

        var unacceptableKeys = new HashSet<SensorReadingKey>();

        foreach (var reading in readings)
        {
            if (reading.Value < minValue || reading.Value > maxValue)
                continue;

            var key = new SensorReadingKey(
                reading.DeviceId,
                reading.Metric,
                reading.TimestampUtc,
                reading.Sequence);

            var reason =
                $"Value {reading.Value.ToString(CultureInfo.InvariantCulture)} " +
                $"is between {minValue.ToString(CultureInfo.InvariantCulture)} " +
                $"and {maxValue.ToString(CultureInfo.InvariantCulture)}.";

            violations.Add(new ReadingRuleViolationResult(
                key,
                rule.Id,
                rule.Name,
                Name,
                reading.Value,
                reason));

            unacceptableKeys.Add(key);
        }

        return new RuleOperatorEvaluation
        {
            Violations = violations,
            UnacceptableReadingKeys = unacceptableKeys,
            EvaluationsPerformed = readings.Count
        };
    }
}