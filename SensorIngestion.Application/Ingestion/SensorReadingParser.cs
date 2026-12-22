using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using SensorIngestion.Domain.Entities;

namespace SensorIngestion.Application.Ingestion;

public sealed class SensorReadingParser
{
    private static readonly Regex TimeZoneRegex = new(
        @"(?:Z|[+-]\d{2}:\d{2})$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public bool TryParse(
        string json,
        out SensorReading? reading,
        out string? error)
    {
        reading = null;
        error = null;

        try
        {
            using var document = JsonDocument.Parse(json);

            var root = document.RootElement;

            if (root.ValueKind != JsonValueKind.Object)
                return Fail("JSON root must be an object.", out error);

            if (!TryGetRequiredString(
                root, "deviceId", out var deviceId))
                return Fail("Invalid or missing deviceId.", out error);

            if (!TryGetRequiredString(
                root, "metric", out var metric))
                return Fail("Invalid or missing metric.", out error);

            if (!TryGetRequiredString(
                root, "ts", out var timestampText))
                return Fail("Invalid or missing ts.", out error);

            if (!TimeZoneRegex.IsMatch(timestampText))
                return Fail("Timestamp must include UTC or an explicit timezone offset.", out error);

            if (!DateTimeOffset.TryParse(
                timestampText,
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var timestamp))
            {
                return Fail("Invalid ISO-8601 timestamp.", out error);
            }

            if (!root.TryGetProperty("value", out var valueElement) ||
                valueElement.ValueKind != JsonValueKind.Number ||
                !valueElement.TryGetDecimal(out var value))
            {
                return Fail("Value must be a valid decimal number.", out error);
            }

            if (!root.TryGetProperty("seq", out var seqElement) ||
                seqElement.ValueKind != JsonValueKind.Number ||
                !seqElement.TryGetInt32(out var sequence))
            {
                return Fail("Sequence must be a valid integer.", out error);
            }

            reading = new SensorReading(
                deviceId,
                metric,
                timestamp.ToUniversalTime(),
                value,
                sequence);

            return true;
        }
        catch (JsonException)
        {
            return Fail("Malformed JSON.", out error);
        }
        catch (ArgumentException ex)
        {
            return Fail(ex.Message, out error);
        }
        catch (OverflowException)
        {
            return Fail("Timestamp is outside the supported range.", out error);
        }
    }

    private static bool TryGetRequiredString(
        JsonElement element,
        string propertyName,
        out string value)
    {
        value = string.Empty;

        if (!element.TryGetProperty(propertyName, out var property) ||
            property.ValueKind != JsonValueKind.String)
        {
            return false;
        }

        value = property.GetString()?.Trim() ?? string.Empty;

        return !string.IsNullOrWhiteSpace(value);
    }

    private static bool Fail(
        string message,
        out string? error)
    {
        error = message;
        return false;
    }
}