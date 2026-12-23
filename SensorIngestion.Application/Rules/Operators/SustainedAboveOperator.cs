using System.Globalization;
using Microsoft.Extensions.Logging;
using SensorIngestion.Domain.Entities;
using SensorIngestion.Domain.Rules;
using SensorIngestion.Domain.ValueObjects;

namespace SensorIngestion.Application.Rules.Operators;

public sealed class SustainedAboveOperator : IRuleOperator
{
    private static readonly TimeSpan AlertCooldown =
        TimeSpan.FromMinutes(5);

    private readonly ILogger<SustainedAboveOperator>? _logger;

    public SustainedAboveOperator(
        ILogger<SustainedAboveOperator>? logger = null)
    {
        _logger = logger;
    }

    public string Name => "SustainedAbove";

    public RuleOperatorEvaluation Evaluate(
        RuleDefinition rule,
        IReadOnlyList<SensorReading> readings,
        DateTimeOffset evaluatedAtUtc)
    {
        var threshold = RuleParameterReader.GetRequiredDecimal(
            rule, "threshold");

        var durationSeconds = RuleParameterReader.GetRequiredPositiveInt(
            rule, "durationSeconds");

        var violations = new List<ReadingRuleViolationResult>();
        var alerts = new List<SensorAlert>();
        var unacceptableKeys = new HashSet<SensorReadingKey>();

        var groups = readings.GroupBy(
            r => new { r.DeviceId, r.Metric });

        foreach (var group in groups)
        {
            var orderedReadings = group
                .OrderBy(r => r.TimestampUtc)
                .ThenBy(r => r.Sequence)
                .ToList();

            var episode = new List<SensorReading>();
            DateTimeOffset? lastAlertTriggeredAt = null;

            foreach (var reading in orderedReadings)
            {
                if (reading.Value > threshold)
                {
                    episode.Add(reading);
                }
                else if (episode.Count > 0)
                {
                    ProcessEpisode(episode, reading.TimestampUtc);
                    episode.Clear();
                }
            }

            // An episode still open at the end of the input is evaluated
            // up to the timestamp of its last observed reading.
            if (episode.Count > 0)
            {
                ProcessEpisode(episode, episode[^1].TimestampUtc);
            }

            void ProcessEpisode(
                List<SensorReading> episodeReadings,
                DateTimeOffset endTs)
            {
                var startTs = episodeReadings[0].TimestampUtc;
                var duration = endTs - startTs;

                if (duration < TimeSpan.FromSeconds(durationSeconds))
                    return;

                var reason =
                    $"Reading belongs to a sustained episode above threshold " +
                    $"{threshold.ToString(CultureInfo.InvariantCulture)} for at least " +
                    $"{durationSeconds} seconds (episode: {startTs:O} to {endTs:O}).";

                // Every reading in a confirmed episode is unacceptable
                // and gets a persisted reading-rule violation.
                foreach (var item in episodeReadings)
                {
                    var key = new SensorReadingKey(
                        item.DeviceId,
                        item.Metric,
                        item.TimestampUtc,
                        item.Sequence);

                    unacceptableKeys.Add(key);

                    violations.Add(new ReadingRuleViolationResult(
                        key,
                        rule.Id,
                        rule.Name,
                        Name,
                        item.Value,
                        reason));
                }

                _logger?.LogInformation(
                    "Sustained episode detected. RuleId={RuleId}, DeviceId={DeviceId}, Metric={Metric}, StartTsUtc={StartTsUtc}, EndTsUtc={EndTsUtc}, DurationSeconds={DurationSeconds}, Threshold={Threshold}.",
                    rule.Id,
                    group.Key.DeviceId,
                    group.Key.Metric,
                    startTs,
                    endTs,
                    duration.TotalSeconds,
                    threshold);

                // Cooldown is based on the event time when the sustained
                // threshold was first reached, not processing wall-clock time.
                var triggeredAt = startTs.AddSeconds(durationSeconds);

                if (lastAlertTriggeredAt.HasValue &&
                    triggeredAt < lastAlertTriggeredAt.Value.Add(AlertCooldown))
                {
                    _logger?.LogInformation(
                        "Alert suppressed by cooldown. RuleId={RuleId}, DeviceId={DeviceId}, Metric={Metric}, TriggeredAtUtc={TriggeredAtUtc}, LastAlertTriggeredAtUtc={LastAlertTriggeredAtUtc}.",
                        rule.Id,
                        group.Key.DeviceId,
                        group.Key.Metric,
                        triggeredAt,
                        lastAlertTriggeredAt.Value);

                    return;
                }

                var peakValue = episodeReadings.Max(r => r.Value);

                var alert = new SensorAlert(
                    rule.Id,
                    rule.Name,
                    group.Key.DeviceId,
                    group.Key.Metric,
                    startTs,
                    endTs,
                    peakValue,
                    evaluatedAtUtc);

                alerts.Add(alert);
                lastAlertTriggeredAt = triggeredAt;

                _logger?.LogWarning(
                    "Sensor alert raised. RuleId={RuleId}, DeviceId={DeviceId}, Metric={Metric}, StartTsUtc={StartTsUtc}, EndTsUtc={EndTsUtc}, PeakValue={PeakValue}.",
                    rule.Id,
                    group.Key.DeviceId,
                    group.Key.Metric,
                    startTs,
                    endTs,
                    peakValue);
            }
        }

        return new RuleOperatorEvaluation
        {
            Violations = violations,
            Alerts = alerts,
            UnacceptableReadingKeys = unacceptableKeys,
            EvaluationsPerformed = readings.Count
        };
    }
}
