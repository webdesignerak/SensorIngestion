using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SensorIngestion.Domain.Entities;

namespace SensorIngestion.Infrastructure.Persistence.Configurations;

public sealed class SensorAlertConfiguration
    : IEntityTypeConfiguration<SensorAlert>
{
    public void Configure(EntityTypeBuilder<SensorAlert> builder)
    {
        builder.ToTable("SensorAlerts");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.RuleId)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(x => x.RuleName)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(x => x.DeviceId)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(x => x.Metric)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(x => x.StartTsUtc)
            .HasColumnType("datetimeoffset(7)");

        builder.Property(x => x.EndTsUtc)
            .HasColumnType("datetimeoffset(7)");

        builder.Property(x => x.CreatedAtUtc)
            .HasColumnType("datetimeoffset(7)");

        builder.Property(x => x.PeakValue)
            .HasPrecision(18, 6);

        builder.HasIndex(x => new
        {
            x.RuleId,
            x.DeviceId,
            x.Metric,
            x.StartTsUtc
        })
            .IsUnique()
            .HasDatabaseName("UX_SensorAlerts_Episode");
    }
}