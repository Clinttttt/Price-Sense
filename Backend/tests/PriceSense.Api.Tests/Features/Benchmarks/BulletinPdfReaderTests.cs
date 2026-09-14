using PriceSense.Api.Features.Benchmarks.SyncDaCaraga;

namespace PriceSense.Api.Tests.Features.Benchmarks;

/// <summary>
/// Reads a real Bantay Presyo PDF end to end.
/// </summary>
/// <remarks>
/// The fixture is a genuine bulletin committed alongside these tests, so the extraction is checked
/// against the document DA actually publishes rather than against text someone typed out. It is one
/// small file, and the alternative — trusting that the layout is what the parser tests assume — is how
/// a scraper rots silently.
/// </remarks>
public sealed class BulletinPdfReaderTests
{
    private const string Fixture = "Fixtures/luha-public-market-2026-09-14.pdf";

    private static Stream Open()
    {
        string path = Path.Combine(AppContext.BaseDirectory, Fixture);

        Assert.True(File.Exists(path), $"Fixture missing: {path}");

        return File.OpenRead(path);
    }

    [Fact]
    public void The_published_bulletin_yields_its_own_provenance()
    {
        using Stream pdf = Open();

        Bulletin bulletin = BulletinPdfReader.Read(pdf);

        Assert.Equal("Surigao del Sur", bulletin.Province);
        Assert.Equal("Tandag City", bulletin.Municipality);
        Assert.Equal("Luha Public Market", bulletin.Market);
        Assert.Equal(new DateOnly(2026, 9, 14), bulletin.MonitoredOn);
    }

    [Fact]
    public void The_published_bulletin_yields_a_plausible_number_of_priced_rows()
    {
        using Stream pdf = Open();

        Bulletin bulletin = BulletinPdfReader.Read(pdf);

        // A day at one market prices a few dozen commodities out of the full monitored list. A count of
        // zero means the layout changed and extraction silently stopped working; a count in the hundreds
        // means headings are being read as data.
        Assert.InRange(bulletin.Rows.Count, 20, 150);
    }

    [Fact]
    public void Every_row_read_carries_a_positive_price_and_a_unit()
    {
        using Stream pdf = Open();

        Bulletin bulletin = BulletinPdfReader.Read(pdf);

        Assert.All(bulletin.Rows, row =>
        {
            Assert.True(row.Average > 0m, $"Non-positive average on '{row.Label}'");
            Assert.False(string.IsNullOrWhiteSpace(row.Unit));
            Assert.False(string.IsNullOrWhiteSpace(row.Label));
        });
    }

    [Fact]
    public void The_range_read_is_internally_consistent()
    {
        using Stream pdf = Open();

        Bulletin bulletin = BulletinPdfReader.Read(pdf);

        // Low must not exceed high, and the average must sit inside the range. A row failing this is a
        // sign the columns were read out of order, which no other check would catch.
        Assert.All(bulletin.Rows, row =>
        {
            Assert.True(row.Low <= row.High, $"Low above high on '{row.Label}'");
            Assert.InRange(row.Average, row.Low, row.High);
        });
    }

    [Fact]
    public void A_known_commodity_is_read_with_the_price_the_bulletin_prints()
    {
        using Stream pdf = Open();

        Bulletin bulletin = BulletinPdfReader.Read(pdf);

        BulletinRow rice = Assert.Single(
            bulletin.Rows.Where(row => row.Label == "Well Milled 1-19% bran streak"));

        Assert.Equal("kg", rice.Unit);
        Assert.Equal(50.00m, rice.Low);
        Assert.Equal(52.00m, rice.High);
        Assert.Equal(50.50m, rice.Average);
    }
}
