using System.Globalization;
using SensorIngestion.Domain.Entities;
using SensorIngestion.Domain.Rules;
using SensorIngestion.Domain.ValueObjects;

namespace SensorIngestion.Application.Rules.Operators;

public abstract class SingleThresholdRuleOperator : IRuleOperator
{
    public abstract string Name { get; }

    protected abstract bool IsViolation(
        decimal value,
        decimal threshold);

    public RuleOperatorEvaluation Evaluate(
        RuleDefinition rule,
        IReadOnlyList<SensorReading> readings,
        DateTimeOffset evaluatedAtUtc)
    {
        var threshold = RuleParameterReader.GetRequiredDecimal(
            rule,
            "threshold");

        var violations = new List<ReadingRuleViolationResult>();

        var unacceptableKeys = new HashSet<SensorReadingKey>();

        foreach (var reading in readings)
        {
            if (!IsViolation(reading.Value, threshold))
                continue;

            var key = new SensorReadingKey(
                reading.DeviceId,
                reading.Metric,
                reading.TimestampUtc,
                reading.Sequence);

            var reason =
                $"Value {reading.Value.ToString(CultureInfo.InvariantCulture)} " +
                $"triggered {Name} with threshold " +
                $"{threshold.ToString(CultureInfo.InvariantCulture)}.";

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

public sealed class GreaterThanOperator : SingleThresholdRuleOperator
{
    public override string Name => "GreaterThan";

    protected override bool IsViolation(decimal value, decimal threshold)
        => value > threshold;
}

public sealed class GreaterThanOrEqualOperator : SingleThresholdRuleOperator
{
    public override string Name => "GreaterThanOrEqual";

    protected override bool IsViolation(decimal value, decimal threshold)
        => value >= threshold;
}

public sealed class LessThanOperator : SingleThresholdRuleOperator
{
    public override string Name => "LessThan";

    protected override bool IsViolation(decimal value, decimal threshold)
        => value < threshold;
}

public sealed class LessThanOrEqualOperator : SingleThresholdRuleOperator
{
    public override string Name => "LessThanOrEqual";

    protected override bool IsViolation(decimal value, decimal threshold)
        => value <= threshold;
}

public sealed class EqualOperator : SingleThresholdRuleOperator
{
    public override string Name => "Equal";

    protected override bool IsViolation(decimal value, decimal threshold)
        => value == threshold;
}

internal static class RuleParameterReader
{
    public static decimal GetRequiredDecimal(
        RuleDefinition rule,
        string parameterName)
    {
        var parameter = rule.Parameters.FirstOrDefault(
            p => string.Equals(
                p.Key,
                parameterName,
                StringComparison.OrdinalIgnoreCase));

        if (parameter.Key == null)
        {
            throw new InvalidOperationException(
                $"Parameter '{parameterName}' is required for rule '{rule.Id}'.");
        }

        return parameter.Value;
    }

    public static int GetRequiredPositiveInt(
        RuleDefinition rule,
        string parameterName)
    {
        var value = GetRequiredDecimal(rule, parameterName);

        if (value <= 0 ||
            value != decimal.Truncate(value) ||
            value > int.MaxValue)
        {
            throw new InvalidOperationException(
                $"Parameter '{parameterName}' must be a positive integer in rule '{rule.Id}'.");
        }

        return decimal.ToInt32(value);
    }
}