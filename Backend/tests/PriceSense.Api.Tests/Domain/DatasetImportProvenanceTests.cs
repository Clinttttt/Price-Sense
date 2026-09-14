using PriceSense.Api.Domain;

namespace PriceSense.Api.Tests.Domain;

/// <summary>
/// The provenance marker that the dataset-status indicator depends on.
/// </summary>
/// <remarks>
/// The interface tells a reader whether the municipal prices on screen were collected or generated. It
/// answers from this marker, so if the constant drifts away from what the seeder writes, the indicator
/// silently starts claiming that generated figures are authorized records. That is the one failure mode
/// worth a dedicated test.
/// </remarks>
public sealed class DatasetImportProvenanceTests
{
    [Fact]
    public void An_import_created_with_the_synthetic_provider_reports_itself_as_synthetic()
    {
        DatasetImport import = DatasetImport.Create(
            fileName: "carcanmadcarlan-synthetic-history.csv",
            sourceProvider: DatasetImport.SyntheticProvider,
            datasetVersion: "demo",
            mode: ImportMode.SkipDuplicates,
            checksumSha256: new string('0', 64),
            importedBy: "seeder",
            utcNow: DateTime.UtcNow);

        Assert.True(import.IsSynthetic);
    }

    [Theory]
    [InlineData("Municipal Agriculture Office — Cantilan")]
    [InlineData("PSA OpenSTAT")]
    [InlineData("synthetic — demo")]
    [InlineData("Synthetic")]
    [InlineData("")]
    public void Any_other_provider_reports_itself_as_collected(string provider)
    {
        // Deliberately case-sensitive and exact. A near-match must not be treated as synthetic, because
        // that would mark a real municipal submission as demonstration data and undermine trust in it.
        DatasetImport import = DatasetImport.Create(
            fileName: "prices.csv",
            sourceProvider: provider,
            datasetVersion: "2026-09",
            mode: ImportMode.SkipDuplicates,
            checksumSha256: new string('0', 64),
            importedBy: "admin@pricesense.local",
            utcNow: DateTime.UtcNow);

        Assert.False(import.IsSynthetic);
    }

    [Fact]
    public void The_marker_is_the_string_the_provenance_pages_display()
    {
        // Pinned because the Data and provenance page, the README and the sources page all quote it.
        Assert.Equal("Synthetic — Demo", DatasetImport.SyntheticProvider);
    }
}
