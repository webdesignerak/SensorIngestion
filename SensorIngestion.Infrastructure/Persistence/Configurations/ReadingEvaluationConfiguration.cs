using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SensorIngestion.Domain.Entities;

namespace SensorIngestion.Infrastructure.Persistence.Configurations;

public sealed class ReadingEvaluationConfiguration
    : IEntityTypeConfiguration<ReadingEvaluation>
{
    public void Configure(EntityTypeBuilder<ReadingEvaluation> builder)
    {
        builder.ToTable("ReadingEvaluations");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.IsAcceptable)
            .IsRequired();

        builder.Property(x => x.EvaluatedAtUtc)
            .HasColumnType("datetimeoffset(7)")
            .IsRequired();

        builder.HasOne<SensorReading>()
            .WithMany()
            .HasForeignKey(x => x.SensorReadingId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => x.SensorReadingId)
            .IsUnique()
            .HasDatabaseName("UX_ReadingEvaluations_SensorReadingId");
    }
}