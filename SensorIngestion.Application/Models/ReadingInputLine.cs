namespace SensorIngestion.Application.Models;

public sealed record ReadingInputLine(
    long LineNumber,
    string Content);