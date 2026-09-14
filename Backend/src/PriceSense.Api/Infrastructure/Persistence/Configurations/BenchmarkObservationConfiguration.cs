using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PriceSense.Api.Domain;

namespace PriceSense.Api.Infrastructure.Persistence.Configurations;

internal sealed class BenchmarkObservationConfiguration : IEntityTypeConfiguration<BenchmarkObservation>
{
    public void Configure(EntityTypeBuilder<BenchmarkObservation> builder)
    {
        builder.ToTable("benchmark_observations");

        builder.HasKey(observation => observation.Id);

        builder.Property(observation => observation.Period).HasColumnType("date").IsRequired();
        builder.Property(observation => observation.Price).HasPrecision(12, 2).IsRequired();
        builder.Property(observation => observation.Unit).HasMaxLength(20).IsRequired();
        builder.Property(observation => observation.Geography).HasMaxLength(80).IsRequired();
        builder.Property(observation => observation.CreatedAt).IsRequired();

        // One published figure per commodity, month and geography. A resync revises rather than
        // appends, which this constraint enforces at the database rather than trusting the handler.
        builder
            .HasIndex(observation => new
            {
                observation.CommodityId,
                observation.Period,
                observation.Geography
            })
            .IsUnique()
            .HasDatabaseName("ux_benchmark_observations_commodity_period_geography");

        builder
            .HasOne(observation => observation.Commodity)
            .WithMany()
            .HasForeignKey(observation => observation.CommodityId)
            .OnDelete(DeleteBehavior.Cascade);

        builder
            .HasOne<DatasetImport>()
            .WithMany()
            .HasForeignKey(observation => observation.DatasetImportId)
            // Provenance is severed rather than cascading: removing an import record must not delete
            // the published figures it recorded.
            .OnDelete(DeleteBehavior.SetNull);
    }
}
