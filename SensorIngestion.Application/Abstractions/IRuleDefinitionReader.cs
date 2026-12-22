using SensorIngestion.Domain.Rules;

namespace SensorIngestion.Application.Abstractions;

public interface IRuleDefinitionReader
{
    Task<IReadOnlyList<RuleDefinition>> ReadAsync(
        string filePath,
        CancellationToken cancellationToken);
}