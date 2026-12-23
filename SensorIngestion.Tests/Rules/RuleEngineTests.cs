using SensorIngestion.Application.Rules;
using SensorIngestion.Application.Rules.Operators;
using SensorIngestion.Domain.Entities;
using SensorIngestion.Domain.Rules;
using SensorIngestion.Domain.ValueObjects;
using Xunit;

namespace SensorIngestion.Tests.Rules;

public sealed class RuleEngineTests
{
    private static readonly DateTimeOffset BaseTime =
        new(2025, 6, 1, 8, 0, 0, TimeSpan.Zero);

    private static RuleEngine CreateEngine()
    {
        IRuleOperator[] operators =
        [
            new GreaterThanOperator(),
            new GreaterThanOrEqualOperator(),
            new LessThanOperator(),
            new LessThanOrEqualOperator(),
            new EqualOperator(),
            new BetweenOperator(),
            new SustainedAboveOperator()
        ];

        return new RuleEngine(
            new RuleOperatorRegistry(operators));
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

    private static RuleDefinition CreateRule(
        string operatorName,
        Dictionary<string, decimal> parameters)
    {
        return new RuleDefinition
        {
            Id = "test-rule",
            Name = "Test Rule",
            Enabled = true,
            Metric = "temperature",
            DeviceId = "PUMP-01",
            Operator = operatorName,
            Parameters = parameters
        };
    }

    private static SensorReadingKey GetKey(SensorReading reading)
    {
        return new SensorReadingKey(
            reading.DeviceId,
            reading.Metric,
            reading.TimestampUtc,
            reading.Sequence);
    }

    [Theory]
    [InlineData("GreaterThan", 80, 81, true)]
    [InlineData("GreaterThan", 80, 80, false)]
    [InlineData("GreaterThanOrEqual", 80, 80, true)]
    [InlineData("LessThan", 80, 79, true)]
    [InlineData("LessThanOrEqual", 80, 80, true)]
    [InlineData("Equal", 80, 80, true)]
    [InlineData("Equal", 80, 81, false)]
    public void ThresholdOperators_ShouldEvaluateCorrectly(
        string operatorName,
        double threshold,
        double value,
        bool expectedViolation)
    {
        var rule = CreateRule(
            operatorName,
            new Dictionary<string, decimal>
            {
                ["threshold"] = (decimal)threshold
            });

        var reading = CreateReading(
            0,
            (decimal)value,
            1);

        var result = CreateEngine().Evaluate(
            [reading],
            [rule],
            BaseTime);

        Assert.Single(result.Classifications);

        Assert.Equal(
            !expectedViolation,
            result.Classifications[0].IsAcceptable);

        Assert.Equal(
            expectedViolation ? 1 : 0,
            result.Violations.Count);
    }

    [Theory]
    [InlineData(9, false)]
    [InlineData(10, true)]
    [InlineData(15, true)]
    [InlineData(21, false)]
    public void BetweenOperator_ShouldIncludeBoundaries(
        int value,
        bool expectedViolation)
    {
        var rule = CreateRule(
            "Between",
            new Dictionary<string, decimal>
            {
                ["minValue"] = 10,
                ["maxValue"] = 20
            });

        var reading = CreateReading(0, value, 1);

        var result = CreateEngine().Evaluate(
            [reading],
            [rule],
            BaseTime);

        Assert.Equal(
            expectedViolation,
            !result.Classifications[0].IsAcceptable);
    }

    [Fact]
    public void SustainedAbove_ShouldDetectEpisodeWithOutOfOrderReadings()
    {
        var rule = CreateRule(
            "SustainedAbove",
            new Dictionary<string, decimal>
            {
                ["threshold"] = 80,
                ["durationSeconds"] = 30
            });

        // Deliberately unordered.
        var readings = new[]
        {
            CreateReading(20, 85, 2),
            CreateReading(0, 82, 1),
            CreateReading(30, 80, 3)
        };

        var result = CreateEngine().Evaluate(
            readings,
            [rule],
            BaseTime.AddMinutes(1));

        var alert = Assert.Single(result.Alerts);

        Assert.Equal(BaseTime, alert.StartTsUtc);
        Assert.Equal(BaseTime.AddSeconds(30), alert.EndTsUtc);
        Assert.Equal(85, alert.PeakValue);

        Assert.Equal(2, result.Classifications.Count(
            x => !x.IsAcceptable));

        Assert.Equal(1, result.Classifications.Count(
            x => x.IsAcceptable));

        // SustainedAbove must persist a violation for each high reading
        // in the confirmed episode.
        Assert.Equal(2, result.Violations.Count);
    }

    [Fact]
    public void SustainedAbove_ShouldNotAlert_WhenDurationIsNotReached()
    {
        var rule = CreateRule(
            "SustainedAbove",
            new Dictionary<string, decimal>
            {
                ["threshold"] = 80,
                ["durationSeconds"] = 30
            });

        var readings = new[]
        {
            CreateReading(0, 85, 1),
            CreateReading(20, 90, 2),
            CreateReading(29, 75, 3)
        };

        var result = CreateEngine().Evaluate(
            readings,
            [rule],
            BaseTime.AddMinutes(1));

        Assert.Empty(result.Alerts);
        Assert.Empty(result.Violations);

        Assert.All(
            result.Classifications,
            x => Assert.True(x.IsAcceptable));
    }

    [Fact]
    public void SustainedAbove_ShouldCloseOpenEpisodeAtLastObservedTime()
    {
        var rule = CreateRule(
            "SustainedAbove",
            new Dictionary<string, decimal>
            {
                ["threshold"] = 80,
                ["durationSeconds"] = 30
            });

        var readings = new[]
        {
            CreateReading(0, 85, 1),
            CreateReading(20, 90, 2),
            CreateReading(35, 92, 3)
        };

        var result = CreateEngine().Evaluate(
            readings,
            [rule],
            BaseTime.AddMinutes(1));

        var alert = Assert.Single(result.Alerts);

        Assert.Equal(BaseTime, alert.StartTsUtc);
        Assert.Equal(BaseTime.AddSeconds(35), alert.EndTsUtc);
        Assert.Equal(92, alert.PeakValue);

        Assert.All(
            result.Classifications,
            x => Assert.False(x.IsAcceptable));
    }

    [Fact]
    public void SustainedAbove_ShouldRespectFiveMinuteCooldown()
    {
        var rule = CreateRule(
            "SustainedAbove",
            new Dictionary<string, decimal>
            {
                ["threshold"] = 80,
                ["durationSeconds"] = 30
            });

        var readings = new[]
        {
            // First episode: trigger at second 30.
            CreateReading(0, 85, 1),
            CreateReading(30, 90, 2),
            CreateReading(40, 70, 3),

            // Second episode: trigger at second 210.
            // It is inside the five-minute cooldown.
            CreateReading(180, 85, 4),
            CreateReading(210, 90, 5),
            CreateReading(220, 70, 6)
        };

        var result = CreateEngine().Evaluate(
            readings,
            [rule],
            BaseTime.AddMinutes(10));

        Assert.Single(result.Alerts);

        // Both sustained episodes violate the rule,
        // even though only one alert is emitted.
        Assert.Equal(
            4,
            result.Classifications.Count(x => !x.IsAcceptable));

        Assert.Equal(4, result.Violations.Count);
    }

    [Fact]
    public void SustainedAbove_ShouldCreateNewAlertAfterCooldown()
    {
        var rule = CreateRule(
            "SustainedAbove",
            new Dictionary<string, decimal>
            {
                ["threshold"] = 80,
                ["durationSeconds"] = 30
            });

        var readings = new[]
        {
            CreateReading(0, 85, 1),
            CreateReading(30, 90, 2),
            CreateReading(40, 70, 3),

            // More than five minutes after the first trigger.
            CreateReading(360, 85, 4),
            CreateReading(390, 95, 5),
            CreateReading(400, 70, 6)
        };

        var result = CreateEngine().Evaluate(
            readings,
            [rule],
            BaseTime.AddMinutes(10));

        Assert.Equal(2, result.Alerts.Count);

        Assert.Equal(
            BaseTime,
            result.Alerts[0].StartTsUtc);

        Assert.Equal(
            BaseTime.AddSeconds(360),
            result.Alerts[1].StartTsUtc);
    }
}