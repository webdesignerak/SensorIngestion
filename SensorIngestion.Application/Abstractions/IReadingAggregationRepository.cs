using SensorIngestion.Application.Models;

namespace SensorIngestion.Application.Abstractions;

public interface IReadingAggregationRepository
{
    Task<IReadOnlyList<AcceptedReadingSample>>
        GetAcceptableReadingsAsync(
            string deviceId,
            string metric,
            DateTimeOffset fromUtc,
            DateTimeOffset toUtc,
            CancellationToken cancellationToken);
}