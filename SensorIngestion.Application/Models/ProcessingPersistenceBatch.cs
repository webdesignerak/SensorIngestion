using SensorIngestion.Application.Rules;
using SensorIngestion.Domain.Entities;

namespace SensorIngestion.Application.Models;

public sealed record ProcessingPersistenceBatch(
    IReadOnlyList<SensorReading> Readings,
    RuleEngineResult EvaluationResult);