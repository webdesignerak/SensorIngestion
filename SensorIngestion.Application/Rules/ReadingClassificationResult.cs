using SensorIngestion.Domain.ValueObjects;

namespace SensorIngestion.Application.Rules;

public sealed record ReadingClassificationResult(
    SensorReadingKey ReadingKey,
    bool IsAcceptable);