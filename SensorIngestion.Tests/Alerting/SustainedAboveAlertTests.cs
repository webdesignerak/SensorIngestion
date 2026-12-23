
using SensorIngestion.Application.Rules.Operators;
using SensorIngestion.Domain.Entities;
using SensorIngestion.Domain.Rules;
using Xunit;

namespace SensorIngestion.Tests.Alerting;

public sealed class SustainedAboveAlertTests
{
    private static readonly DateTimeOffset BaseTime =
        new(2025, 6, 1, 8, 0, 0, TimeSpan.Zero);

    private static RuleDefinition CreateRule()
    {
        return new RuleDefinition
        {
            Id = "temperature-sustained",
            Name = "Sustained High Temperature",
            Enabled = true,
            Metric = "temperature",
            DeviceId = "PUMP-01",
            Operator = "SustainedAbove",
            Parameters = new Dictionary<string, decimal>
            {
                ["threshold"] = 80,
                ["durationSeconds"] = 30
            }
        };
    }

    private static SensorReading CreateReading(
        int seconds,
        decimal value,
        int sequence)
    {
        return new SensorReading(
            "PUMP-01",
            "temperature",
            BaseTime.AddSeconds(seconds),
            value,
            sequence);
    }

    [Fact]
    public void Evaluate_ShouldCreateAlert_WhenThresholdIsExceededForRequiredDuration()
    {
        var readings = new[]
        {
            CreateReading(0, 85, 1),
            CreateReading(15, 90, 2),
            CreateReading(30, 95, 3),
            CreateReading(40, 75, 4)
        };

        var result = new SustainedAboveOperator().Evaluate(
            CreateRule(),
            readings,
            BaseTime.AddMinutes(1));

        var alert = Assert.Single(result.Alerts);

        Assert.Equal("temperature-sustained", alert.RuleId);
        Assert.Equal("PUMP-01", alert.DeviceId);
        Assert.Equal("temperature", alert.Metric);
        Assert.Equal(BaseTime, alert.StartTsUtc);
        Assert.Equal(BaseTime.AddSeconds(40), alert.EndTsUtc);
        Assert.Equal(95m, alert.PeakValue);
        Assert.Equal(3, result.Violations.Count);
    }

    [Fact]
    public void Evaluate_ShouldNotCreateAlert_WhenCooldownHasNotExpired()
    {
        var readings = new[]
        {
            // First episode: trigger at second 30.
            CreateReading(0, 85, 1),
            CreateReading(30, 90, 2),
            CreateReading(40, 70, 3),

            // Second episode: trigger at second 210.
            // Still inside the five-minute cooldown.
            CreateReading(180, 85, 4),
            CreateReading(210, 95, 5),
            CreateReading(220, 70, 6)
        };

        var result = new SustainedAboveOperator().Evaluate(
            CreateRule(),
            readings,
            BaseTime.AddMinutes(10));

        Assert.Single(result.Alerts);

        // Cooldown suppresses the second alert, not the violations.
        Assert.Equal(4, result.UnacceptableReadingKeys.Count);
        Assert.Equal(4, result.Violations.Count);
    }

    [Fact]
    public void Evaluate_ShouldCreateNewAlert_WhenCooldownHasExpired()
    {
        var readings = new[]
        {
            // First episode: trigger at second 30.
            CreateReading(0, 85, 1),
            CreateReading(30, 90, 2),
            CreateReading(40, 70, 3),

            // Second episode: trigger at second 390.
            // More than five minutes after the first trigger.
            CreateReading(360, 85, 4),
            CreateReading(390, 95, 5),
            CreateReading(400, 70, 6)
        };

        var result = new SustainedAboveOperator().Evaluate(
            CreateRule(),
            readings,
            BaseTime.AddMinutes(10));

        //Assert.Equal(2, result.Alerts.Count);

        var alerts = result.Alerts
            .OrderBy(x => x.StartTsUtc)
            .ToList();

        Assert.Equal(2, alerts.Count);

        Assert.Equal(BaseTime, alerts[0].StartTsUtc);

        Assert.Equal(
            BaseTime.AddSeconds(360),
            alerts[1].StartTsUtc);
    }

    [Fact]
    public void Evaluate_ShouldNotCreateMultipleAlertsForSingleEpisode()
    {
        var readings = new[]
        {
            CreateReading(0, 85, 1),
            CreateReading(15, 90, 2),
            CreateReading(30, 95, 3),
            CreateReading(45, 100, 4),
            CreateReading(60, 105, 5),
            CreateReading(70, 75, 6)
        };

        var result = new SustainedAboveOperator().Evaluate(
            CreateRule(),
            readings,
            BaseTime.AddMinutes(2));

        Assert.Single(result.Alerts);

        Assert.Equal(
            5,
            result.UnacceptableReadingKeys.Count);
    }
}
