using SensorIngestion.Application.Models;

namespace SensorIngestion.Application.Abstractions;

public interface IProcessingResultRepository
{
    Task<ProcessingPersistenceResult> SaveAsync(
        ProcessingPersistenceBatch batch,
        CancellationToken cancellationToken);
}