using SensorIngestion.Application.Abstractions;
using SensorIngestion.Application.Ingestion;
using SensorIngestion.Application.Models;
using SensorIngestion.Application.Rules;

namespace SensorIngestion.Application.Processing;

public sealed class SensorProcessingService
{
    private readonly ReadingIngestionService _ingestionService;
    private readonly IRuleDefinitionReader _ruleReader;
    private readonly RuleEngine _ruleEngine;
    private readonly IProcessingResultRepository _repository;

    public SensorProcessingService(
        ReadingIngestionService ingestionService,
        IRuleDefinitionReader ruleReader,
        RuleEngine ruleEngine,
        IProcessingResultRepository repository)
    {
        _ingestionService = ingestionService;
        _ruleReader = ruleReader;
        _ruleEngine = ruleEngine;
        _repository = repository;
    }

    public async Task<ProcessingReport> ProcessAsync(
        string readingsFilePath,
        string rulesFilePath,
        CancellationToken cancellationToken)
    {
        // Load rules.
        var rules = await _ruleReader.ReadAsync(
            rulesFilePath,
            cancellationToken);

        // Read, validate, deduplicate and sort readings.
        var ingestion = await _ingestionService.IngestAsync(
            readingsFilePath,
            cancellationToken);

        // Evaluate all valid and unique readings.
        var evaluation = _ruleEngine.Evaluate(
            ingestion.Readings,
            rules,
            DateTimeOffset.UtcNow);

        // Persist all outputs transactionally.
        var persistence = await _repository.SaveAsync(
            new ProcessingPersistenceBatch(
                ingestion.Readings,
                evaluation),
            cancellationToken);

        return new ProcessingReport
        {
            TotalLinesRead = ingestion.TotalLinesRead,
            ParsedReadings = ingestion.ParsedReadings,
            UniqueReadingsProcessed = ingestion.Readings.Count,
            StoredReadings = ingestion.Readings.Count,
            NewReadingsInserted = persistence.ReadingsInserted,
            DuplicatesRemoved = ingestion.DuplicateReadings,
            InvalidRecordsRejected = ingestion.InvalidRecordsCount,
            RulesLoaded = rules.Count,
            RuleEvaluationsPerformed =
                evaluation.RuleEvaluationsPerformed,
            AcceptableReadings = evaluation.Classifications.Count(
                x => x.IsAcceptable),
            UnacceptableReadings = evaluation.Classifications.Count(
                x => !x.IsAcceptable),
            RuleViolations = evaluation.Violations.Count,
            AlertsGenerated = evaluation.Alerts.Count,
            AlertsInserted = persistence.AlertsInserted,
            InvalidRecords = ingestion.InvalidRecords
        };
    }
}