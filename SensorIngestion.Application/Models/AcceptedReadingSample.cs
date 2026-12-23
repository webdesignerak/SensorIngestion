namespace SensorIngestion.Application.Models;

public sealed record AcceptedReadingSample(
    DateTimeOffset TimestampUtc,
    decimal Value);