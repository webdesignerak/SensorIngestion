using System.Text.Json;
using SensorIngestion.Application.Abstractions;
using SensorIngestion.Domain.Rules;

namespace SensorIngestion.Infrastructure.Files;

public sealed class JsonRuleDefinitionReader : IRuleDefinitionReader
{
    private static readonly HashSet<string> CoreProperties =
        new(StringComparer.OrdinalIgnoreCase)
        {
            "id",
            "name",
            "enabled",
            "metric",
            "deviceId",
            "operator",
            "parameters"
        };

    public async Task<IReadOnlyList<RuleDefinition>> ReadAsync(
        string filePath,
        CancellationToken cancellationToken)
    {
        var json = await File.ReadAllTextAsync(
            filePath,
            cancellationToken);

        using var document = JsonDocument.Parse(json);

        if (document.RootElement.ValueKind != JsonValueKind.Array)
        {
            throw new InvalidDataException(
                "Rules JSON root must be an array.");
        }

        var rules = new List<RuleDefinition>();
        var ruleIds = new HashSet<string>(StringComparer.Ordinal);

        foreach (var item in document.RootElement.EnumerateArray())
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (item.ValueKind != JsonValueKind.Object)
            {
                throw new InvalidDataException(
                    "Each rule must be a JSON object.");
            }

            var id = GetRequiredString(item, "id");
            var name = GetRequiredString(item, "name");
            var metric = GetRequiredString(item, "metric");
            var operatorName = GetRequiredString(item, "operator");
            var enabled = GetRequiredBoolean(item, "enabled");

            if (!ruleIds.Add(id))
            {
                throw new InvalidDataException(
                    $"Duplicate rule ID: {id}");
            }

            string? deviceId = null;

            if (item.TryGetProperty("deviceId", out var deviceElement) &&
                deviceElement.ValueKind != JsonValueKind.Null)
            {
                if (deviceElement.ValueKind != JsonValueKind.String)
                {
                    throw new InvalidDataException(
                        $"Invalid deviceId in rule '{id}'.");
                }

                deviceId = deviceElement.GetString()?.Trim();

                if (string.IsNullOrWhiteSpace(deviceId))
                    deviceId = null;
            }

            var parameters =
                new Dictionary<string, decimal>(
                    StringComparer.OrdinalIgnoreCase);

            // Nested parameters are supported.
            if (item.TryGetProperty("parameters", out var parameterElement))
            {
                if (parameterElement.ValueKind != JsonValueKind.Object)
                {
                    throw new InvalidDataException(
                        $"Parameters in rule '{id}' must be an object.");
                }

                ReadParameters(parameterElement, parameters, id);
            }

            // Flat operator parameters are supported too.
            foreach (var property in item.EnumerateObject())
            {
                if (CoreProperties.Contains(property.Name))
                    continue;

                AddParameter(
                    parameters,
                    property.Name,
                    property.Value,
                    id);
            }

            rules.Add(new RuleDefinition
            {
                Id = id,
                Name = name,
                Enabled = enabled,
                Metric = metric,
                DeviceId = deviceId,
                Operator = operatorName,
                Parameters = parameters
            });
        }

        return rules;
    }

    private static void ReadParameters(
        JsonElement element,
        Dictionary<string, decimal> parameters,
        string ruleId)
    {
        foreach (var property in element.EnumerateObject())
        {
            AddParameter(
                parameters,
                property.Name,
                property.Value,
                ruleId);
        }
    }

    private static void AddParameter(
        Dictionary<string, decimal> parameters,
        string name,
        JsonElement value,
        string ruleId)
    {
        if (value.ValueKind != JsonValueKind.Number ||
            !value.TryGetDecimal(out var number))
        {
            throw new InvalidDataException(
                $"Parameter '{name}' in rule '{ruleId}' must be numeric.");
        }

        if (!parameters.TryAdd(name, number))
        {
            throw new InvalidDataException(
                $"Duplicate parameter '{name}' in rule '{ruleId}'.");
        }
    }

    private static string GetRequiredString(
        JsonElement element,
        string propertyName)
    {
        if (!element.TryGetProperty(propertyName, out var property) ||
            property.ValueKind != JsonValueKind.String)
        {
            throw new InvalidDataException(
                $"Required string '{propertyName}' is missing.");
        }

        var value = property.GetString()?.Trim();

        if (string.IsNullOrWhiteSpace(value))
        {
            throw new InvalidDataException(
                $"Required string '{propertyName}' is empty.");
        }

        return value;
    }

    private static bool GetRequiredBoolean(
        JsonElement element,
        string propertyName)
    {
        if (!element.TryGetProperty(propertyName, out var property) ||
            (property.ValueKind != JsonValueKind.True &&
             property.ValueKind != JsonValueKind.False))
        {
            throw new InvalidDataException(
                $"Required boolean '{propertyName}' is missing.");
        }

        return property.GetBoolean();
    }
}