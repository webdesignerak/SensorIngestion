using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SensorIngestion.Domain.Entities;

namespace SensorIngestion.Infrastructure.Persistence.Configurations;

public sealed class RuleViolationConfiguration
    : IEntityTypeConfiguration<RuleViolation>
{
    public void Configure(EntityTypeBuilder<RuleViolation> builder)
    {
        builder.ToTable("RuleViolations");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.RuleId)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(x => x.RuleName)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(x => x.Operator)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(x => x.ActualValue)
            .HasPrecision(18, 6);

        builder.Property(x => x.Reason)
            .HasMaxLength(1000)
            .IsRequired();

        builder.Property(x => x.OccurredAtUtc)
            .HasColumnType("datetimeoffset(7)");

        builder.HasOne<SensorReading>()
            .WithMany()
            .HasForeignKey(x => x.SensorReadingId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => new
        {
            x.SensorReadingId,
            x.RuleId
        })
            .IsUnique()
            .HasDatabaseName("UX_RuleViolations_Reading_Rule");
    }
}