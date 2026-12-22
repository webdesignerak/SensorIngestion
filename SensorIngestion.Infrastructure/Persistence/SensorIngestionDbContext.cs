using Microsoft.EntityFrameworkCore;
using SensorIngestion.Domain.Entities;

namespace SensorIngestion.Infrastructure.Persistence;

public sealed class SensorIngestionDbContext : DbContext
{
    public SensorIngestionDbContext(
        DbContextOptions<SensorIngestionDbContext> options)
        : base(options)
    {
    }

    public DbSet<SensorReading> SensorReadings => Set<SensorReading>();

    public DbSet<ReadingEvaluation> ReadingEvaluations => Set<ReadingEvaluation>();

    public DbSet<RuleViolation> RuleViolations => Set<RuleViolation>();

    public DbSet<SensorAlert> SensorAlerts => Set<SensorAlert>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(SensorIngestionDbContext).Assembly);
    }
}