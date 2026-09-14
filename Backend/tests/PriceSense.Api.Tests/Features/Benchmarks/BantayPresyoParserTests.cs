using PriceSense.Api.Features.Benchmarks.SyncDaCaraga;

namespace PriceSense.Api.Tests.Features.Benchmarks;

/// <summary>
/// Reading a DA Bantay Presyo bulletin.
/// </summary>
/// <remarks>
/// The fixture is real text extracted from the Luha Public Market bulletin for 14 September 2026,
/// including the awkward parts: a specification that wrapped onto its own line, commodity group labels
/// running into the commodity name, and rows left blank because nothing was traded.
/// </remarks>
public sealed class BantayPresyoParserTests
{
    /// <summary>Lines as they come out of the PDF, verbatim.</summary>
    private static string[] Fixture() =>
    [
        "Bantay Presyo Monitoring",
        "Retail Price of Selected Agri-Fishery Commodities",
        "Province : Surigao del Sur",
        "Municipality/City : Tandag City",
        "Market Monitored : Luha Public Market",
        "Date of Monitoring : September 14, 2026",
        "Commodity Group Commodities Specifications Unit LOW HIGH PREVAILING AVERAGE",
        "Basmati kg",
        "Glutinous White kg 55.00 60.00 60.00 58.25",
        "Well Milled 1-19% bran streak kg 50.00 52.00 50.00 50.50",
        "Regular Milled 20-40% bran streak kg 45.00 49.00 47.00 47.00",
        "Black Rice kg 80.00 80.00 80.00 80.00",
        "Brown Rice kg",
        "LEGUMES Mungbean kg 100.00 100.00 100.00 100.00",
        "Bangus, Large Large (1-2 pcs) kg 200.00 200.00 200.00 200.00",
        "Male, Medium (12-14",
        "Galunggong, Local pcs/kg) kg",
        "LOWLAND VEGETABLES Tomato 15-18 pcs/kg kg 100.00 120.00 100.00 107.50"
    ];

    [Fact]
    public void The_bulletin_states_where_and_when_it_was_collected()
    {
        Bulletin bulletin = BantayPresyoParser.Parse(Fixture());

        Assert.Equal("Surigao del Sur", bulletin.Province);
        Assert.Equal("Tandag City", bulletin.Municipality);
        Assert.Equal("Luha Public Market", bulletin.Market);
        Assert.Equal(new DateOnly(2026, 9, 14), bulletin.MonitoredOn);
    }

    [Fact]
    public void Only_rows_carrying_a_price_are_read()
    {
        // Basmati, Brown Rice and Galunggong were printed but not priced. They are absent rather than
        // recorded as zero, because a blank means "not observed" and a zero would mean "free".
        Bulletin bulletin = BantayPresyoParser.Parse(Fixture());

        Assert.Equal(7, bulletin.Rows.Count);
        Assert.DoesNotContain(bulletin.Rows, row => row.Label.Contains("Basmati"));
        Assert.DoesNotContain(bulletin.Rows, row => row.Label.Contains("Brown Rice"));
        Assert.DoesNotContain(bulletin.Rows, row => row.Label.Contains("Galunggong"));
    }

    [Fact]
    public void The_four_price_columns_are_read_in_order()
    {
        Bulletin bulletin = BantayPresyoParser.Parse(Fixture());
        BulletinRow row = bulletin.Rows.Single(item => item.Label.StartsWith("Well Milled"));

        Assert.Equal("Well Milled 1-19% bran streak", row.Label);
        Assert.Equal("kg", row.Unit);
        Assert.Equal(50.00m, row.Low);
        Assert.Equal(52.00m, row.High);
        Assert.Equal(50.00m, row.Prevailing);
        Assert.Equal(50.50m, row.Average);
    }

    [Fact]
    public void A_commodity_group_label_stays_with_the_row_it_prefixes()
    {
        // The extracted text runs the group into the commodity, and the mapping step needs the whole
        // string to match against, so it is kept rather than guessed apart here.
        Bulletin bulletin = BantayPresyoParser.Parse(Fixture());

        Assert.Contains(bulletin.Rows, row => row.Label == "LEGUMES Mungbean");
        Assert.Contains(bulletin.Rows, row => row.Label == "LOWLAND VEGETABLES Tomato 15-18 pcs/kg");
    }

    [Fact]
    public void The_column_heading_is_not_mistaken_for_data()
    {
        Assert.False(BantayPresyoParser.TryReadRow(
            "Commodity Group Commodities Specifications Unit LOW HIGH PREVAILING AVERAGE",
            out BulletinRow? row));

        Assert.Null(row);
    }

    [Theory]
    [InlineData("Bantay Presyo Monitoring")]
    [InlineData("Retail Price of Selected Agri-Fishery Commodities")]
    [InlineData("Male, Medium (12-14")]
    [InlineData("IMPORTED")]
    [InlineData("")]
    [InlineData("   ")]
    public void Text_that_is_not_a_priced_row_is_rejected(string line)
    {
        Assert.False(BantayPresyoParser.TryReadRow(line, out _));
    }

    [Fact]
    public void A_row_whose_trailing_token_is_not_a_unit_is_rejected()
    {
        // Guards against a stray numeric footnote being read as a price against whatever preceded it.
        Assert.False(BantayPresyoParser.TryReadRow("Page 1 of 3 2026", out _));
        Assert.False(BantayPresyoParser.TryReadRow("Total households 5943", out _));
    }

    [Fact]
    public void A_thousands_separator_is_understood()
    {
        Assert.True(BantayPresyoParser.TryReadRow(
            "Salmon Head, Imported kg 1,200.00 1,400.00 1,300.00 1,300.00",
            out BulletinRow? row));

        Assert.Equal(1_300.00m, row!.Average);
        Assert.Equal(1_200.00m, row.Low);
    }

    [Fact]
    public void A_partially_filled_row_falls_back_to_the_figure_that_was_printed()
    {
        // Some bulletins print only a prevailing price. Refusing the row would discard a real
        // observation; inventing the missing columns would fabricate a range.
        Assert.True(BantayPresyoParser.TryReadRow("Eggs, Medium pc 8.50", out BulletinRow? row));

        Assert.Equal(8.50m, row!.Average);
        Assert.Equal(8.50m, row.Low);
        Assert.Equal(8.50m, row.High);
    }

    [Fact]
    public void A_zero_price_is_not_an_observation()
    {
        Assert.False(BantayPresyoParser.TryReadRow("Tilapia kg 0.00 0.00 0.00 0.00", out _));
    }

    [Theory]
    [InlineData("September 14, 2026", 2026, 9, 14)]
    [InlineData("September 4, 2026", 2026, 9, 4)]
    [InlineData("Sept 14, 2026", 0, 0, 0)]
    [InlineData("Sep 14, 2026", 2026, 9, 14)]
    [InlineData("14 September 2026", 2026, 9, 14)]
    public void The_monitoring_date_is_read_from_the_document(string value, int year, int month, int day)
    {
        DateOnly? parsed = BantayPresyoParser.ParseDate(value);

        if (year == 0)
        {
            // An unrecognised format returns null rather than a guess. A wrong month would file a
            // day's prices against the wrong period and quietly corrupt every trend built on it.
            Assert.Null(parsed);
            return;
        }

        Assert.Equal(new DateOnly(year, month, day), parsed);
    }

    [Fact]
    public void A_bulletin_with_no_header_still_yields_its_rows()
    {
        // Robustness against a layout change in the header block: the prices are the valuable part and
        // should not be lost because a caption moved.
        Bulletin bulletin = BantayPresyoParser.Parse(
        [
            "Well Milled 1-19% bran streak kg 50.00 52.00 50.00 50.50"
        ]);

        Assert.Null(bulletin.Province);
        Assert.Null(bulletin.MonitoredOn);
        Assert.Single(bulletin.Rows);
    }

    [Fact]
    public void Parsing_nothing_yields_nothing_rather_than_failing()
    {
        Bulletin bulletin = BantayPresyoParser.Parse([]);

        Assert.Empty(bulletin.Rows);
        Assert.Null(bulletin.Market);
    }
}
