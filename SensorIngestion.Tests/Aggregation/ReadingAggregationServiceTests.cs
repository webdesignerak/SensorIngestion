using SensorIngestion.Application.Abstractions;
using SensorIngestion.Application.Aggregation;
using SensorIngestion.Application.Models;
using Xunit;

namespace SensorIngestion.Tests.Aggregation;

public sealed class ReadingAggregationServiceTests
{
    private static readonly DateTimeOffset From =
        new(2025, 6, 1, 8, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task GetAsync_ShouldAggregateValuesIntoTimeBuckets()
    {
        var samples = new[]
        {
            new AcceptedReadingSample(From, 10m),
            new AcceptedReadingSample(From.AddSeconds(5), 20m),
            new AcceptedReadingSample(From.AddSeconds(9), 30m),
            new AcceptedReadingSample(From.AddSeconds(10), 40m),
            new AcceptedReadingSample(From.AddSeconds(20), 50m)
        };

        var repository = new FakeAggregationRepository(samples);

        var service = new ReadingAggregationService(repository);

        var result = await service.GetAsync(
            new ReadingAggregationQuery(
                "PUMP-01",
                "temperature",
                From,
                From.AddSeconds(25),
                10),
            CancellationToken.None);

        Assert.Equal(3, result.Count);

        // First bucket: [0, 10)
        Assert.Equal(From, result[0].BucketStartUtc);
        Assert.Equal(3, result[0].Count);
        Assert.Equal(20m, result[0].Average);
        Assert.Equal(10m, result[0].Min);
        Assert.Equal(30m, result[0].Max);

        // Second bucket: [10, 20)
        Assert.Equal(From.AddSeconds(10), result[1].BucketStartUtc);
        Assert.Equal(1, result[1].Count);
        Assert.Equal(40m, result[1].Average);

        // Third bucket: [20, 25)
        Assert.Equal(From.AddSeconds(20), result[2].BucketStartUtc);
        Assert.Equal(1, result[2].Count);
        Assert.Equal(50m, result[2].Average);
    }

    [Fact]
    public async Task GetAsync_ShouldReturnEmptyList_WhenNoAcceptableReadingsExist()
    {
        var repository = new FakeAggregationRepository(
            Array.Empty<AcceptedReadingSample>());

        var service = new ReadingAggregationService(repository);

        var result = await service.GetAsync(
            new ReadingAggregationQuery(
                "PUMP-01",
                "temperature",
                From,
                From.AddMinutes(1),
                10),
            CancellationToken.None);

        Assert.Empty(result);
    }

    [Fact]
    public async Task GetAsync_ShouldRejectInvalidBucketSize()
    {
        var repository = new FakeAggregationRepository(
            Array.Empty<AcceptedReadingSample>());

        var service = new ReadingAggregationService(repository);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.GetAsync(
                new ReadingAggregationQuery(
                    "PUMP-01",
                    "temperature",
                    From,
                    From.AddMinutes(1),
                    0),
                CancellationToken.None));
    }

    private sealed class FakeAggregationRepository(
        IReadOnlyList<AcceptedReadingSample> samples)
        : IReadingAggregationRepository
    {
        public Task<IReadOnlyList<AcceptedReadingSample>>
            GetAcceptableReadingsAsync(
                string deviceId,
                string metric,
                DateTimeOffset fromUtc,
                DateTimeOffset toUtc,
                CancellationToken cancellationToken)
        {
            return Task.FromResult(samples);
        }
    }
}