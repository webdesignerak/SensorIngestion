namespace SensorIngestion.Application.Aggregation;

public sealed record ReadingBucketAggregation(
    DateTimeOffset BucketStartUtc,
    long Count,
    decimal Average,
    decimal Min,
    decimal Max);