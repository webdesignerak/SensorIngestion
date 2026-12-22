namespace SensorIngestion.Application.Models;

public sealed class ProcessingPersistenceResult
{
    public int ReadingsInserted { get; set; }

    public int EvaluationsInserted { get; set; }

    public int ViolationsInserted { get; set; }

    public int AlertsInserted { get; set; }
}