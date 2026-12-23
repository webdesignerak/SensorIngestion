namespace SensorIngestion.Application.Aggregation;

public sealed record ReadingAggregationQuery(
    string DeviceId,
    string Metric,
    DateTimeOffset From,
    DateTimeOffset To,
    int BucketSeconds);