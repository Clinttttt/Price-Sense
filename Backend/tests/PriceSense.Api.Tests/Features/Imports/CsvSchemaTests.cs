using PriceSense.Api.Features.Imports.ImportCsv;

namespace PriceSense.Api.Tests.Features.Imports;

/// <summary>
/// The importer is deliberately forgiving about how a month or a price is written, because a real
/// spreadsheet from a municipal office will not match one canonical format. These tests pin down
/// exactly how far that tolerance goes — and, more importantly, where it stops.
/// </summary>
public sealed class CsvSchemaTests
{
    [Theory]
    [InlineData("2024-01", 2024, 1)]
    [InlineData("2024/01", 2024, 1)]
    [InlineData("202401", 2024, 1)]
    [InlineData("Jan 2024", 2024, 1)]
    [InlineData("January 2024", 2024, 1)]
    [InlineData("Sep 2026", 2026, 9)]
    [InlineData("December 2025", 2025, 12)]
    [InlineData("01-2024", 2024, 1)]
    [InlineData("01/2024", 2024, 1)]
    [InlineData("2024-01-15", 2024, 1)]
    public void TryParsePeriod_accepts_the_documented_month_formats(string input, int year, int month)
    {
        Assert.True(CsvSchema.TryParsePeriod(input, out DateOnly period));
        Assert.Equal(new DateOnly(year, month, 1), period);
    }

    [Fact]
    public void TryParsePeriod_normalises_any_day_to_the_first_of_its_month()
    {
        // Every analytic aligns series by period, so a mid-month date must not create a second,
        // separate month.
        Assert.True(CsvSchema.TryParsePeriod("2024-03-28", out DateOnly period));
        Assert.Equal(new DateOnly(2024, 3, 1), period);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    [InlineData("not a date")]
    [InlineData("Smarch 2024")]
    public void TryParsePeriod_rejects_what_it_cannot_read(string? input)
    {
        // Rejected, never guessed. A wrong month silently misfiles an observation.
        Assert.False(CsvSchema.TryParsePeriod(input, out _));
    }

    [Theory]
    [InlineData("52.00", 52.00)]
    [InlineData("52", 52)]
    [InlineData("1234.50", 1234.50)]
    public void TryParsePrice_reads_a_plain_number(string input, decimal expected)
    {
        Assert.True(CsvSchema.TryParsePrice(input, out decimal price));
        Assert.Equal(expected, price);
    }

    [Theory]
    // Exported spreadsheets carry currency symbols and separators; the number is still unambiguous.
    [InlineData("P 82.75", 82.75)]
    [InlineData("\u20B182.75", 82.75)]
    [InlineData("1,234.50", 1234.50)]
    [InlineData("PHP 45.00", 45.00)]
    [InlineData(" 45.00 ", 45.00)]
    public void TryParsePrice_strips_currency_and_grouping(string input, decimal expected)
    {
        Assert.True(CsvSchema.TryParsePrice(input, out decimal price));
        Assert.Equal(expected, price);
    }

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    [InlineData("notanumber")]
    [InlineData("0")]
    [InlineData("0.00")]
    [InlineData("-5.00")]
    public void TryParsePrice_rejects_anything_that_is_not_a_positive_price(string? input)
    {
        // Zero matters most here: a zero would be stored as a real observation and would drag every
        // average, trend and anomaly figure for that commodity.
        Assert.False(CsvSchema.TryParsePrice(input, out _));
    }

    [Theory]
    [InlineData("Period", "period")]
    [InlineData("PERIOD", "period")]
    [InlineData("Month/Year", "monthyear")]
    [InlineData("  Commodity  ", "commodity")]
    [InlineData("Commodity Code", "commoditycode")]
    [InlineData("Retail Price", "retailprice")]
    public void NormalizeHeader_ignores_case_spacing_and_punctuation(string input, string expected)
    {
        Assert.Equal(expected, CsvSchema.NormalizeHeader(input));
    }

    [Fact]
    public void Every_column_alias_normalises_to_itself()
    {
        // A typo in an alias list would make that alias unmatchable, and the failure would look like
        // a user's file being wrong rather than the platform being wrong.
        string[][] aliasSets =
        [
            CsvSchema.PeriodAliases,
            CsvSchema.CommodityAliases,
            CsvSchema.MunicipalityAliases,
            CsvSchema.PriceAliases,
            CsvSchema.UnitAliases
        ];

        foreach (string alias in aliasSets.SelectMany(set => set))
        {
            Assert.Equal(alias, CsvSchema.NormalizeHeader(alias));
        }
    }

    [Fact]
    public void Column_aliases_do_not_overlap_between_fields()
    {
        // An alias appearing in two lists would bind one spreadsheet column to two fields, and which
        // one won would depend on match order.
        var seen = new Dictionary<string, string>();

        void Register(string field, IEnumerable<string> aliases)
        {
            foreach (string alias in aliases)
            {
                Assert.False(
                    seen.TryGetValue(alias, out string? owner),
                    $"Alias '{alias}' is claimed by both {owner} and {field}.");

                seen[alias] = field;
            }
        }

        Register("period", CsvSchema.PeriodAliases);
        Register("commodity", CsvSchema.CommodityAliases);
        Register("municipality", CsvSchema.MunicipalityAliases);
        Register("price", CsvSchema.PriceAliases);
        Register("unit", CsvSchema.UnitAliases);
    }
}
