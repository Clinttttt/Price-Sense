using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PriceSense.Api.Domain;

namespace PriceSense.Api.Infrastructure.Persistence.Configurations;

internal sealed class MunicipalityConfiguration : IEntityTypeConfiguration<Municipality>
{
    public void Configure(EntityTypeBuilder<Municipality> builder)
    {
        builder.ToTable("municipalities");

        builder.HasKey(municipality => municipality.Id);

        // Fixed reference data, so identifiers are assigned rather than generated. Seeded rows are
        // referenced by imports and by the frontend and must not shift.
        builder.Property(municipality => municipality.Id).ValueGeneratedNever();

        builder.Property(municipality => municipality.Code).HasMaxLength(8).IsRequired();
        builder.Property(municipality => municipality.Name).HasMaxLength(80).IsRequired();
        builder.Property(municipality => municipality.Slug).HasMaxLength(80).IsRequired();

        builder.Property(municipality => municipality.PsgcCode).HasMaxLength(12).IsRequired();
        builder.Property(municipality => municipality.IncomeClass).HasMaxLength(16).IsRequired();
        builder.Property(municipality => municipality.CoastalWaters).HasMaxLength(60).IsRequired();
        builder.Property(municipality => municipality.EconomicProfile).HasMaxLength(400);

        builder.Property(municipality => municipality.LandAreaSqKm).HasPrecision(9, 2);
        builder.Property(municipality => municipality.PovertyIncidencePercent).HasPrecision(5, 2);
        builder.Property(municipality => municipality.PovertyIncidenceLower90).HasPrecision(5, 2);
        builder.Property(municipality => municipality.PovertyIncidenceUpper90).HasPrecision(5, 2);

        // Derived from stored columns, so it is computed on read rather than persisted.
        builder.Ignore(municipality => municipality.PopulationDensity);

        builder.HasIndex(municipality => municipality.Code).IsUnique();
        builder.HasIndex(municipality => municipality.Slug).IsUnique();
        builder.HasIndex(municipality => municipality.PsgcCode).IsUnique();

        builder.HasData(Municipality.All);
    }
}

internal sealed class CommodityConfiguration : IEntityTypeConfiguration<Commodity>
{
    public void Configure(EntityTypeBuilder<Commodity> builder)
    {
        builder.ToTable("commodities");

        builder.HasKey(commodity => commodity.Id);

        builder.Property(commodity => commodity.Code).HasMaxLength(40).IsRequired();
        builder.Property(commodity => commodity.Name).HasMaxLength(120).IsRequired();
        builder.Property(commodity => commodity.LocalName).HasMaxLength(60);
        builder.Property(commodity => commodity.DefaultUnit).HasMaxLength(20).IsRequired();
        builder.Property(commodity => commodity.Note).HasMaxLength(400);
        builder.Property(commodity => commodity.DisplayOrder).IsRequired();

        builder.Property(commodity => commodity.PsaTableId).HasMaxLength(24);
        builder.Property(commodity => commodity.PsaLabel).HasMaxLength(160);

        // Derived from the two columns above.
        builder.Ignore(commodity => commodity.HasPsaSeries);

        // Stored as text so a migration that reorders the enum cannot silently reclassify history.
        builder.Property(commodity => commodity.Category)
            .HasConversion<string>()
            .HasMaxLength(24)
            .IsRequired();

        builder.Property(commodity => commodity.Tier)
            .HasConversion<string>()
            .HasMaxLength(24)
            .IsRequired();

        builder.Property(commodity => commodity.IsActive).IsRequired();
        builder.Property(commodity => commodity.CreatedAt).IsRequired();

        builder.HasIndex(commodity => commodity.Code).IsUnique();
        builder.HasIndex(commodity => commodity.Name);
        builder.HasIndex(commodity => new { commodity.Category, commodity.DisplayOrder });
    }
}
