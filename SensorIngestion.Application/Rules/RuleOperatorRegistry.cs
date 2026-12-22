using SensorIngestion.Domain.Rules;

namespace SensorIngestion.Application.Rules;

public sealed class RuleOperatorRegistry
{
    private readonly Dictionary<string, IRuleOperator> _operators;

    public RuleOperatorRegistry(IEnumerable<IRuleOperator> operators)
    {
        _operators = new Dictionary<string, IRuleOperator>(
            StringComparer.OrdinalIgnoreCase);

        foreach (var op in operators)
        {
            if (!_operators.TryAdd(op.Name, op))
            {
                throw new InvalidOperationException(
                    $"Duplicate rule operator: {op.Name}");
            }
        }
    }

    public IRuleOperator Get(string name)
    {
        if (!_operators.TryGetValue(name, out var op))
        {
            throw new InvalidOperationException(
                $"Unknown rule operator: {name}");
        }

        return op;
    }
}