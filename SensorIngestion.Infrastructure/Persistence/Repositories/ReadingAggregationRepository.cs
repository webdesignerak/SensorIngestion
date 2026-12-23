using Microsoft.EntityFrameworkCore;
using SensorIngestion.Application.Abstractions;
using SensorIngestion.Application.Models;
using SensorIngestion.Infrastructure.Persistence;

namespace SensorIngestion.Infrastructure.Persistence.Repositories;

public sealed class ReadingAggregationRepository
    : IReadingAggregationRepository
{
    private readonly SensorIngestionDbContext _db;

    public ReadingAggregationRepository(
        SensorIngestionDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<AcceptedReadingSample>>
        GetAcceptableReadingsAsync(
            string deviceId,
            string metric,
            DateTimeOffset fromUtc,
            DateTimeOffset toUtc,
            CancellationToken cancellationToken)
    {
        var query =
            from reading in _db.SensorReadings.AsNoTracking()

            join evaluation in _db.ReadingEvaluations.AsNoTracking()
                on reading.Id equals evaluation.SensorReadingId

            where evaluation.IsAcceptable &&
                  reading.DeviceId == deviceId &&
                  reading.Metric == metric &&
                  reading.TimestampUtc >= fromUtc &&
                  reading.TimestampUtc < toUtc

            orderby reading.TimestampUtc

            select new AcceptedReadingSample(
                reading.TimestampUtc,
                reading.Value);

        return await query.ToListAsync(cancellationToken);
    }
}