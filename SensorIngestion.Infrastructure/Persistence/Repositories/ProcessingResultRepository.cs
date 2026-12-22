using Microsoft.EntityFrameworkCore;
using SensorIngestion.Application.Abstractions;
using SensorIngestion.Application.Models;
using SensorIngestion.Application.Rules;
using SensorIngestion.Domain.Entities;
using SensorIngestion.Domain.ValueObjects;
using SensorIngestion.Infrastructure.Persistence;

namespace SensorIngestion.Infrastructure.Persistence.Repositories;

public sealed class ProcessingResultRepository
    : IProcessingResultRepository
{
    private readonly SensorIngestionDbContext _db;

    public ProcessingResultRepository(SensorIngestionDbContext db)
    {
        _db = db;
    }

    public async Task<ProcessingPersistenceResult> SaveAsync(
        ProcessingPersistenceBatch batch,
        CancellationToken cancellationToken)
    {
        var result = new ProcessingPersistenceResult();

        var readings = batch.Readings
            .GroupBy(GetKey)
            .Select(g => g.First())
            .ToList();

        if (readings.Count == 0)
            return result;

        await using var transaction =
            await _db.Database.BeginTransactionAsync(cancellationToken);

        var minTimestamp = readings.Min(x => x.TimestampUtc);
        var maxTimestamp = readings.Max(x => x.TimestampUtc);

        // Load existing readings in the input time range.
        var existingReadings = await _db.SensorReadings
            .AsNoTracking()
            .Where(x =>
                x.TimestampUtc >= minTimestamp &&
                x.TimestampUtc <= maxTimestamp)
            .ToListAsync(cancellationToken);

        var readingsByKey = existingReadings.ToDictionary(GetKey);

        // Insert only readings that do not already exist.
        var newReadings = readings
            .Where(x => !readingsByKey.ContainsKey(GetKey(x)))
            .ToList();

        _db.SensorReadings.AddRange(newReadings);

        await _db.SaveChangesAsync(cancellationToken);

        result.ReadingsInserted = newReadings.Count;

        foreach (var reading in newReadings)
            readingsByKey.Add(GetKey(reading), reading);

        var readingIds = readings
            .Select(x => readingsByKey[GetKey(x)].Id)
            .Distinct()
            .ToList();

        var readingIdByKey = readings.ToDictionary(
            GetKey,
            x => readingsByKey[GetKey(x)].Id);

        // Insert missing classifications.
        var existingEvaluationIds = await _db.ReadingEvaluations
            .AsNoTracking()
            .Where(x => readingIds.Contains(x.SensorReadingId))
            .Select(x => x.SensorReadingId)
            .ToHashSetAsync(cancellationToken);

        var classifications = batch.EvaluationResult.Classifications
            .ToDictionary(x => x.ReadingKey);

        foreach (var reading in readings)
        {
            var key = GetKey(reading);
            var readingId = readingIdByKey[key];

            if (existingEvaluationIds.Contains(readingId))
                continue;

            if (!classifications.TryGetValue(key, out var classification))
            {
                throw new InvalidOperationException(
                    $"Classification not found for reading {readingId}.");
            }

            _db.ReadingEvaluations.Add(
                new ReadingEvaluation(
                    readingId,
                    classification.IsAcceptable,
                    DateTimeOffset.UtcNow));

            result.EvaluationsInserted++;
        }

        // Insert missing rule violations.
        var existingViolations = await _db.RuleViolations
            .AsNoTracking()
            .Where(x => readingIds.Contains(x.SensorReadingId))
            .Select(x => new
            {
                x.SensorReadingId,
                x.RuleId
            })
            .ToListAsync(cancellationToken);

        var violationKeys = existingViolations
            .Select(x => (x.SensorReadingId, x.RuleId))
            .ToHashSet();

        foreach (var violation in batch.EvaluationResult.Violations)
        {
            if (!readingIdByKey.TryGetValue(
                    violation.ReadingKey,
                    out var readingId))
            {
                throw new InvalidOperationException(
                    $"Reading not found for rule violation '{violation.RuleId}'.");
            }

            if (!violationKeys.Add((readingId, violation.RuleId)))
                continue;

            _db.RuleViolations.Add(new RuleViolation(
                readingId,
                violation.RuleId,
                violation.RuleName,
                violation.Operator,
                violation.ActualValue,
                violation.Reason,
                violation.ReadingKey.TimestampUtc));

            result.ViolationsInserted++;
        }

        // Insert missing alerts using their natural episode key.
        var alerts = batch.EvaluationResult.Alerts;

        if (alerts.Count > 0)
        {
            var minAlertStart = alerts.Min(x => x.StartTsUtc);
            var maxAlertStart = alerts.Max(x => x.StartTsUtc);

            var existingAlerts = await _db.SensorAlerts
                .AsNoTracking()
                .Where(x =>
                    x.StartTsUtc >= minAlertStart &&
                    x.StartTsUtc <= maxAlertStart)
                .ToListAsync(cancellationToken);

            var alertKeys = existingAlerts
                .Select(GetAlertKey)
                .ToHashSet();

            foreach (var alert in alerts)
            {
                if (!alertKeys.Add(GetAlertKey(alert)))
                    continue;

                _db.SensorAlerts.Add(alert);
                result.AlertsInserted++;
            }
        }

        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return result;
    }

    private static SensorReadingKey GetKey(SensorReading reading)
    {
        return new SensorReadingKey(
            reading.DeviceId,
            reading.Metric,
            reading.TimestampUtc,
            reading.Sequence);
    }

    private static (
        string RuleId,
        string DeviceId,
        string Metric,
        DateTimeOffset StartTsUtc) GetAlertKey(SensorAlert alert)
    {
        return (
            alert.RuleId,
            alert.DeviceId,
            alert.Metric,
            alert.StartTsUtc);
    }
}