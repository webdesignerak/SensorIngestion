using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SensorIngestion.Application.Processing;

namespace SensorIngestion.Api.HostedServices;

public sealed class InitialProcessingHostedService : IHostedService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IHostEnvironment _environment;
    private readonly ILogger<InitialProcessingHostedService> _logger;

    public InitialProcessingHostedService(
        IServiceScopeFactory scopeFactory,
        IHostEnvironment environment,
        ILogger<InitialProcessingHostedService> logger)
    {
        _scopeFactory = scopeFactory;
        _environment = environment;
        _logger = logger;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        var seedDirectory = Path.Combine(
            _environment.ContentRootPath,
            "SeedData");

        var readingsPath = Path.Combine(
            seedDirectory,
            "readings.jsonl");

        var rulesPath = Path.Combine(
            seedDirectory,
            "rules.json");

        if (!File.Exists(readingsPath))
            throw new FileNotFoundException("Readings file not found.", readingsPath);

        if (!File.Exists(rulesPath))
            throw new FileNotFoundException("Rules file not found.", rulesPath);

        await using var scope = _scopeFactory.CreateAsyncScope();

        var processor = scope.ServiceProvider
            .GetRequiredService<SensorProcessingService>();

        var report = await processor.ProcessAsync(
            readingsPath,
            rulesPath,
            cancellationToken);

        _logger.LogInformation(
            """
            SENSOR PROCESSING REPORT
            Total lines: {TotalLines}
            Parsed readings: {ParsedReadings}
            Unique readings: {UniqueReadings}
            Stored readings: {StoredReadings}
            Newly inserted readings: {NewReadingsInserted}
            Duplicates removed: {Duplicates}
            Invalid records: {Invalid}
            Rules loaded: {Rules}
            Rule evaluations: {Evaluations}
            Acceptable readings: {Acceptable}
            Unacceptable readings: {Unacceptable}
            Rule violations: {Violations}
            Alerts generated: {Alerts}
            Alerts inserted: {AlertsInserted}
            """,
            report.TotalLinesRead,
            report.ParsedReadings,
            report.UniqueReadingsProcessed,
            report.StoredReadings,
            report.NewReadingsInserted,
            report.DuplicatesRemoved,
            report.InvalidRecordsRejected,
            report.RulesLoaded,
            report.RuleEvaluationsPerformed,
            report.AcceptableReadings,
            report.UnacceptableReadings,
            report.RuleViolations,
            report.AlertsGenerated,
            report.AlertsInserted);

        foreach (var invalid in report.InvalidRecords)
        {
            _logger.LogWarning(
                "Invalid reading at line {LineNumber}: {Reason}",
                invalid.LineNumber,
                invalid.Reason);
        }
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }
}