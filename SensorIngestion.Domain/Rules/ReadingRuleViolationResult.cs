using SensorIngestion.Domain.ValueObjects;

namespace SensorIngestion.Domain.Rules;

public sealed record ReadingRuleViolationResult(
    SensorReadingKey ReadingKey,
    string RuleId,
    string RuleName,
    string Operator,
    decimal ActualValue,
    string Reason
);