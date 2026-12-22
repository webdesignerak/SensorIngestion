namespace SensorIngestion.Application.Ingestion;

public sealed record InvalidReadingRecord(
    long LineNumber,
    string Reason);