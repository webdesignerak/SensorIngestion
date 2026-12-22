namespace SensorIngestion.Domain.Rules;

public sealed class RuleDefinition
{
    public string Id { get; init; } = string.Empty;

    public string Name { get; init; } = string.Empty;

    public bool Enabled { get; init; }

    public string Metric { get; init; } = string.Empty;

    public string? DeviceId { get; init; }

    public string Operator { get; init; } = string.Empty;

    public Dictionary<string, decimal> Parameters { get; init; } = new();

    public bool AppliesTo(
        string deviceId,
        string metric)
    {
        return Enabled &&
               string.Equals(
                   Metric,
                   metric,
                   StringComparison.OrdinalIgnoreCase) &&
               (string.IsNullOrWhiteSpace(DeviceId) ||
                string.Equals(
                    DeviceId,
                    deviceId,
                    StringComparison.OrdinalIgnoreCase));
    }
}