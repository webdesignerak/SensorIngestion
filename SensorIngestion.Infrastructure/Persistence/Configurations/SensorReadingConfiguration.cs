using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SensorIngestion.Domain.Entities;

namespace SensorIngestion.Infrastructure.Persistence.Configurations;

public sealed class SensorReadingConfiguration
    : IEntityTypeConfiguration<SensorReading>
{
    public void Configure(EntityTypeBuilder<SensorReading> builder)
    {
        builder.ToTable("SensorReadings");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.DeviceId)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(x => x.Metric)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(x => x.TimestampUtc)
            .HasColumnType("datetimeoffset(7)")
            .IsRequired();

        builder.Property(x => x.Value)
            .HasPrecision(18, 6)
            .IsRequired();

        builder.Property(x => x.Sequence)
            .IsRequired();

        builder.HasIndex(x => new
        {
            x.DeviceId,
            x.Metric,
            x.TimestampUtc,
            x.Sequence
        })
            .IsUnique()
            .HasDatabaseName("UX_SensorReadings_NaturalKey");
    }
}