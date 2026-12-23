using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using SensorIngestion.Application.Models;
using SensorIngestion.Application.Rules;
using SensorIngestion.Domain.Entities;
using SensorIngestion.Domain.Rules;
using SensorIngestion.Domain.ValueObjects;
using SensorIngestion.Infrastructure.Persistence;
using SensorIngestion.Infrastructure.Persistence.Repositories;
using Xunit;

namespace SensorIngestion.Tests.Persistence;

public sealed class ProcessingResultRepositoryTests
{
    [Fact]
    public async Task SaveAsync_ShouldNotInsertDuplicates_WhenExecutedTwice()
    {
        var connectionString =
            Environment.GetEnvironmentVariable(
                "SENSOR_INGESTION_TEST_CONNECTION");

        Assert.False(
            string.IsNullOrWhiteSpace(connectionString),
            "Set SENSOR_INGESTION_TEST_CONNECTION before running integration tests.");

        var connectionBuilder =
            new SqlConnectionStringBuilder(connectionString)
            {
                InitialCatalog = "SensorIngestion_IntegrationTests",
                TrustServerCertificate = true
            };

        var options = new DbContextOptionsBuilder<SensorIngestionDbContext>()
            .UseSqlServer(connectionBuilder.ConnectionString)
            .Options;

        await using var db = new SensorIngestionDbContext(options);

        // Only the dedicated integration-test database is affected.
        await db.Database.EnsureDeletedAsync();

        try
        {
            await db.Database.EnsureCreatedAsync();

            var timestamp = new DateTimeOffset(
                2025, 6, 1, 8, 0, 0, TimeSpan.Zero);

            var readings = new List<SensorReading>
            {
                new("PUMP-01", "temperature", timestamp, 90m, 1),
                new("PUMP-01", "temperature", timestamp.AddSeconds(10), 85m, 2)
            };

            var firstKey = GetKey(readings[0]);
            var secondKey = GetKey(readings[1]);

            var violation = new ReadingRuleViolationResult(
                firstKey,
                "temperature-high",
                "High Temperature",
                "GreaterThan",
                90m,
                "Temperature exceeded the allowed threshold.");

            var alert = new SensorAlert(
                "overheating",
                "Overheating Sustained",
                "PUMP-01",
                "temperature",
                timestamp,
                timestamp.AddSeconds(30),
                95m,
                timestamp.AddMinutes(1));

            var evaluation = new RuleEngineResult
            {
                Classifications =
                [
                    new ReadingClassificationResult(firstKey, false),
                    new ReadingClassificationResult(secondKey, true)
                ],
                Violations = [violation],
                Alerts = [alert],
                RuleEvaluationsPerformed = 2
            };

            var batch = new ProcessingPersistenceBatch(
                readings,
                evaluation);

            var repository = new ProcessingResultRepository(db);

            // First execution.
            var firstSave = await repository.SaveAsync(
                batch,
                CancellationToken.None);

            Assert.Equal(2, firstSave.ReadingsInserted);
            Assert.Equal(2, firstSave.EvaluationsInserted);
            Assert.Equal(1, firstSave.ViolationsInserted);
            Assert.Equal(1, firstSave.AlertsInserted);

            // Second execution with exactly the same input.
            var secondSave = await repository.SaveAsync(
                batch,
                CancellationToken.None);

            Assert.Equal(0, secondSave.ReadingsInserted);
            Assert.Equal(0, secondSave.EvaluationsInserted);
            Assert.Equal(0, secondSave.ViolationsInserted);
            Assert.Equal(0, secondSave.AlertsInserted);

            // Verify actual database contents.
            Assert.Equal(
                2,
                await db.SensorReadings.CountAsync());

            Assert.Equal(
                2,
                await db.ReadingEvaluations.CountAsync());

            Assert.Equal(
                1,
                await db.RuleViolations.CountAsync());

            Assert.Equal(
                1,
                await db.SensorAlerts.CountAsync());
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }

    private static SensorReadingKey GetKey(SensorReading reading)
    {
        return new SensorReadingKey(
            reading.DeviceId,
            reading.Metric,
            reading.TimestampUtc,
            reading.Sequence);
    }
}