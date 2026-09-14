using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PriceSense.Api.Domain;

namespace PriceSense.Api.Infrastructure.Persistence.Configurations;

internal sealed class PriceObservationConfiguration : IEntityTypeConfiguration<PriceObservation>
{
    public void Configure(EntityTypeBuilder<PriceObservation> builder)
    {
        builder.ToTable("price_observations");

        builder.HasKey(observation => observation.Id);

        builder.Property(observation => observation.Period)
            .HasColumnType("date")
            .IsRequired();

        builder.Property(observation => observation.Price)
            .HasPrecision(12, 2)
            .IsRequired();

        builder.Property(observation => observation.Unit).HasMaxLength(20).IsRequired();
        builder.Property(observation => observation.CreatedAt).IsRequired();

        // Duplicate prevention and incremental import both fall out of this constraint, so neither
        // has to be reimplemented — and forgotten — in application code.
        builder
            .HasIndex(observation => new
            {
                observation.CommodityId,
                observation.MunicipalityId,
                observation.Period
            })
            .IsUnique()
            .HasDatabaseName("ux_price_observations_commodity_municipality_period");

        // The primary analytics query shape: one commodity in one municipality over a date range.
        builder
            .HasIndex(observation => new
            {
                observation.CommodityId,
                observation.MunicipalityId,
                observation.Period,
                observation.Price
            })
            .HasDatabaseName("ix_price_observations_series");

        // Supports the cross-municipality comparison and dashboard queries, which filter by period
        // first rather than by commodity.
        builder
            .HasIndex(observation => new { observation.Period, observation.CommodityId })
            .HasDatabaseName("ix_price_observations_period_commodity");

        builder
            .HasOne(observation => observation.Commodity)
            .WithMany(commodity => commodity.Observations)
            .HasForeignKey(observation => observation.CommodityId)
            // Observations are never deleted to remove a commodity: that would silently rewrite
            // every historical statistic that used them.
            .OnDelete(DeleteBehavior.Restrict);

        builder
            .HasOne(observation => observation.Municipality)
            .WithMany(municipality => municipality.Observations)
            .HasForeignKey(observation => observation.MunicipalityId)
            .OnDelete(DeleteBehavior.Restrict);

        builder
            .HasOne(observation => observation.DatasetImport)
            .WithMany(import => import.Observations)
            .HasForeignKey(observation => observation.DatasetImportId)
            // Provenance is severed rather than cascading: deleting an import record must not
            // destroy the observations it produced.
            .OnDelete(DeleteBehavior.SetNull);
    }
}
