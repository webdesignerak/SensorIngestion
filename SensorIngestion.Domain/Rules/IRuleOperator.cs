using SensorIngestion.Domain.Entities;

namespace SensorIngestion.Domain.Rules;

public interface IRuleOperator
{
    string Name { get; }

    RuleOperatorEvaluation Evaluate(
        RuleDefinition rule,
        IReadOnlyList<SensorReading> readings,
        DateTimeOffset evaluatedAtUtc);
}