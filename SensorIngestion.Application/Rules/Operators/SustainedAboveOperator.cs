using SensorIngestion.Domain.Entities;
using SensorIngestion.Domain.Rules;
using SensorIngestion.Domain.ValueObjects;

namespace SensorIngestion.Application.Rules.Operators;

public sealed class SustainedAboveOperator : IRuleOperator
{
    private static readonly TimeSpan AlertCooldown =
        TimeSpan.FromMinutes(5);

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
                else
                {
                    if (episode.Count > 0)
                    {
                        ProcessEpisode(
                            episode,
                            reading.TimestampUtc);

                        episode.Clear();
                    }
                }
            }

            // Handle an episode that is still open at the end of observed data.
            if (episode.Count > 0)
            {
                ProcessEpisode(
                    episode,
                    episode[^1].TimestampUtc);
            }

            void ProcessEpisode(
                List<SensorReading> episodeReadings,
                DateTimeOffset endTs)
            {
                var startTs = episodeReadings[0].TimestampUtc;

                if (endTs - startTs <
                    TimeSpan.FromSeconds(durationSeconds))
                {
                    return;
                }

                // Every reading in a confirmed sustained episode
                // is excluded from acceptable aggregation.
                foreach (var item in episodeReadings)
                {
                    unacceptableKeys.Add(new SensorReadingKey(
                        item.DeviceId,
                        item.Metric,
                        item.TimestampUtc,
                        item.Sequence));
                }

                // The sustained condition is reached at this event time.
                var triggeredAt = startTs.AddSeconds(durationSeconds);

                if (lastAlertTriggeredAt.HasValue &&
                    triggeredAt < lastAlertTriggeredAt.Value.Add(AlertCooldown))
                {
                    return;
                }

                var peakValue = episodeReadings.Max(r => r.Value);

                alerts.Add(new SensorAlert(
                    rule.Id,
                    rule.Name,
                    group.Key.DeviceId,
                    group.Key.Metric,
                    startTs,
                    endTs,
                    peakValue,
                    evaluatedAtUtc));

                lastAlertTriggeredAt = triggeredAt;
            }
        }

        return new RuleOperatorEvaluation
        {
            Alerts = alerts,
            UnacceptableReadingKeys = unacceptableKeys,
            EvaluationsPerformed = readings.Count
        };
    }
}