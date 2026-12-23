using SensorIngestion.Application.Abstractions;

namespace SensorIngestion.Application.Aggregation;

public sealed class ReadingAggregationService
{
    private readonly IReadingAggregationRepository _repository;

    public ReadingAggregationService(
        IReadingAggregationRepository repository)
    {
        _repository = repository;
    }

    public async Task<IReadOnlyList<ReadingBucketAggregation>> GetAsync(
        ReadingAggregationQuery request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.DeviceId))
        {
            throw new ArgumentException(
                "DeviceId is required.");
        }

        if (string.IsNullOrWhiteSpace(request.Metric))
        {
            throw new ArgumentException(
                "Metric is required.");
        }

        if (request.From >= request.To)
        {
            throw new ArgumentException(
                "'From' must be earlier than 'To'.");
        }

        if (request.BucketSeconds <= 0)
        {
            throw new ArgumentException(
                "BucketSeconds must be greater than zero.");
        }

        var fromUtc = request.From.ToUniversalTime();
        var toUtc = request.To.ToUniversalTime();

        if (fromUtc >= toUtc)
        {
            throw new ArgumentException(
                "'From' must be earlier than 'To'.");
        }

        var samples = await _repository.GetAcceptableReadingsAsync(
            request.DeviceId.Trim(),
            request.Metric.Trim(),
            fromUtc,
            toUtc,
            cancellationToken);

        var bucketTicks =
            (long)request.BucketSeconds * TimeSpan.TicksPerSecond;

        var result = samples
            .GroupBy(sample =>
                (sample.TimestampUtc.ToUniversalTime() - fromUtc).Ticks
                / bucketTicks)
            .OrderBy(group => group.Key)
            .Select(group => new ReadingBucketAggregation(
                fromUtc.AddTicks(group.Key * bucketTicks),
                group.LongCount(),
                group.Average(x => x.Value),
                group.Min(x => x.Value),
                group.Max(x => x.Value)))
            .ToList();

        return result;
    }
}