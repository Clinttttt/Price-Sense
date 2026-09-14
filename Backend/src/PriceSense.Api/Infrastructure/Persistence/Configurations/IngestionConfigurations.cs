using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PriceSense.Api.Domain;

namespace PriceSense.Api.Infrastructure.Persistence.Configurations;

internal sealed class DatasetImportConfiguration : IEntityTypeConfiguration<DatasetImport>
{
    public void Configure(EntityTypeBuilder<DatasetImport> builder)
    {
        builder.ToTable("dataset_imports");

        builder.HasKey(import => import.Id);

        // Derived from SourceProvider. Queries that need it in SQL compare against
        // DatasetImport.SyntheticProvider directly, which EF can translate.
        builder.Ignore(import => import.IsSynthetic);
        builder.Property(import => import.Id).ValueGeneratedNever();

        builder.Property(import => import.FileName).HasMaxLength(260).IsRequired();
        builder.Property(import => import.SourceProvider).HasMaxLength(160).IsRequired();
        builder.Property(import => import.DatasetVersion).HasMaxLength(60).IsRequired();
        builder.Property(import => import.ImportedBy).HasMaxLength(160).IsRequired();
        builder.Property(import => import.ChecksumSha256).HasMaxLength(64).IsRequired();
        builder.Property(import => import.FailureReason).HasMaxLength(500);

        builder.Property(import => import.Status).HasConversion<string>().HasMaxLength(24).IsRequired();
        builder.Property(import => import.Mode).HasConversion<string>().HasMaxLength(24).IsRequired();

        builder.Property(import => import.CoverageStart).HasColumnType("date");
        builder.Property(import => import.CoverageEnd).HasColumnType("date");
        builder.Property(import => import.ImportedAt).IsRequired();

        // Not unique: re-importing the same file in overwrite mode is legitimate reprocessing.
        // The checksum identifies a repeat so the caller can be warned, not blocked.
        builder.HasIndex(import => import.ChecksumSha256);
        builder.HasIndex(import => import.ImportedAt);
    }
}

internal sealed class ImportRowErrorConfiguration : IEntityTypeConfiguration<ImportRowError>
{
    public void Configure(EntityTypeBuilder<ImportRowError> builder)
    {
        builder.ToTable("import_row_errors");

        builder.HasKey(error => error.Id);

        builder.Property(error => error.ColumnName).HasMaxLength(60).IsRequired();
        builder.Property(error => error.RawValue).HasMaxLength(200).IsRequired();
        builder.Property(error => error.Message).HasMaxLength(300).IsRequired();

        builder
            .HasOne<DatasetImport>()
            .WithMany(import => import.RowErrors)
            .HasForeignKey(error => error.DatasetImportId)
            // Row errors only have meaning as part of their import, so they go with it.
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(error => new { error.DatasetImportId, error.RowNumber });
    }
}

internal sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("users");

        builder.HasKey(user => user.Id);
        builder.Property(user => user.Id).ValueGeneratedNever();

        builder.Property(user => user.Email).HasMaxLength(256).IsRequired();
        builder.Property(user => user.PasswordHash).HasMaxLength(400).IsRequired();
        builder.Property(user => user.DisplayName).HasMaxLength(120).IsRequired();
        builder.Property(user => user.Role).HasConversion<string>().HasMaxLength(24).IsRequired();
        builder.Property(user => user.CreatedAt).IsRequired();

        // Email is normalised to lowercase by the entity, so a plain unique index is sufficient.
        builder.HasIndex(user => user.Email).IsUnique();
    }
}
