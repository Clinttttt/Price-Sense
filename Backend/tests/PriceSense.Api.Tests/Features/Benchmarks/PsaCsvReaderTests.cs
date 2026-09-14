using PriceSense.Api.Features.Benchmarks.SyncPsa;

namespace PriceSense.Api.Tests.Features.Benchmarks;

/// <summary>
/// Parses PSA OpenSTAT's wide CSV. Every case here is taken from the shape the live API actually
/// returns, including the two that would corrupt the benchmark silently if mishandled: the
/// <c>Annual</c> aggregate column, and <c>..</c> for a cell PSA does not publish.
/// </summary>
public sealed class PsaCsvReaderTests
{
    private static (string Code, string Label, string Index)[] Batch(params string[] labels) =>
        [.. labels.Select((label, index) => ($"CODE_{index}", label, index.ToString()))];

    [Fact]
    public void Parses_a_real_response_shape()
    {
        // Exactly the layout the live API returned for Surigao del Sur rice.
        const string csv = """
            "Geolocation","Commodity","2025 January","2025 February","2025 March"
            "....Surigao del Sur","RICE, WELL-MILLED, 1 KG",53.69,53.62,51.67
            """;

        IReadOnlyList<PsaSeriesResult> results =
            PsaCsvReader.Parse(csv, Batch("RICE, WELL-MILLED, 1 KG"));

        PsaSeriesResult series = Assert.Single(results);

        Assert.Null(series.Problem);
        Assert.Equal(3, series.Points.Count);
        Assert.Equal(new DateOnly(2025, 1, 1), series.Points[0].Period);
        Assert.Equal(53.69m, series.Points[0].Price);
        Assert.Equal(51.67m, series.Points[2].Price);
    }

    [Fact]
    public void Quoted_labels_containing_commas_are_split_correctly()
    {
        // PSA labels are full of commas, so a naive split on ',' would shred both the label and every
        // column after it.
        const string csv = """
            "Geolocation","Commodity","2025 January"
            "....Surigao del Sur","FRESH FISH, ROUND SCAD, GALUNGGONG, MEDIUM, 1 KG",195.50
            """;

        IReadOnlyList<PsaSeriesResult> results =
            PsaCsvReader.Parse(csv, Batch("FRESH FISH, ROUND SCAD, GALUNGGONG, MEDIUM, 1 KG"));

        PsaSeriesResult series = Assert.Single(results);

        Assert.Null(series.Problem);
        Assert.Equal(195.50m, Assert.Single(series.Points).Price);
    }

    [Fact]
    public void The_annual_column_is_excluded()
    {
        // PSA ships Annual as a thirteenth column. Storing it would create a phantom month whose
        // value is an average, poisoning every month-over-month calculation.
        const string csv = """
            "Geolocation","Commodity","2025 January","2025 February","2025 Annual"
            "....Surigao del Sur","TOMATO, 1 KG",60.00,62.00,61.00
            """;

        IReadOnlyList<PsaSeriesResult> results = PsaCsvReader.Parse(csv, Batch("TOMATO, 1 KG"));
        PsaSeriesResult series = Assert.Single(results);

        Assert.Equal(2, series.Points.Count);
        Assert.All(series.Points, point => Assert.InRange(point.Period.Month, 1, 2));
        Assert.DoesNotContain(series.Points, point => point.Price == 61.00m);
    }

    [Fact]
    public void Unpublished_cells_are_skipped_not_zeroed()
    {
        // PSA writes ".." where it publishes nothing. A zero here would be read as a real price of
        // zero by every analytic downstream.
        const string csv = """
            "Geolocation","Commodity","2025 January","2025 February","2025 March"
            "....Surigao del Sur","CABBAGE, 1 KG",70.00,..,72.00
            """;

        IReadOnlyList<PsaSeriesResult> results = PsaCsvReader.Parse(csv, Batch("CABBAGE, 1 KG"));
        PsaSeriesResult series = Assert.Single(results);

        Assert.Equal(2, series.Points.Count);
        Assert.DoesNotContain(series.Points, point => point.Price == 0m);
        Assert.Equal(new DateOnly(2025, 1, 1), series.Points[0].Period);
        Assert.Equal(new DateOnly(2025, 3, 1), series.Points[1].Period);
    }

    [Fact]
    public void A_series_with_no_published_figures_reports_a_problem_rather_than_an_empty_success()
    {
        // The whole row is unpublished. This must surface as "PSA publishes nothing here", which the
        // UI shows honestly, rather than as a successful sync of zero rows.
        const string csv = """
            "Geolocation","Commodity","2025 January","2025 February"
            "....Surigao del Sur","FRESH FISH, TILAPIA, MEDIUM, 1 KG",..,..
            """;

        IReadOnlyList<PsaSeriesResult> results =
            PsaCsvReader.Parse(csv, Batch("FRESH FISH, TILAPIA, MEDIUM, 1 KG"));

        PsaSeriesResult series = Assert.Single(results);

        Assert.NotNull(series.Problem);
        Assert.Empty(series.Points);
    }

    [Fact]
    public void A_commodity_absent_from_the_response_is_reported()
    {
        const string csv = """
            "Geolocation","Commodity","2025 January"
            "....Surigao del Sur","TOMATO, 1 KG",60.00
            """;

        IReadOnlyList<PsaSeriesResult> results =
            PsaCsvReader.Parse(csv, Batch("TOMATO, 1 KG", "SQUASH, 1 KG"));

        Assert.Equal(2, results.Count);
        Assert.Null(results.Single(item => item.Label == "TOMATO, 1 KG").Problem);
        Assert.NotNull(results.Single(item => item.Label == "SQUASH, 1 KG").Problem);
    }

    [Fact]
    public void Multiple_commodities_in_one_response_are_separated_by_label()
    {
        const string csv = """
            "Geolocation","Commodity","2025 January","2025 February"
            "....Surigao del Sur","RICE, WELL-MILLED, 1 KG",53.69,53.62
            "....Surigao del Sur","RICE, REGULAR-MILLED, 1 KG",49.74,49.58
            """;

        IReadOnlyList<PsaSeriesResult> results =
            PsaCsvReader.Parse(csv, Batch("RICE, WELL-MILLED, 1 KG", "RICE, REGULAR-MILLED, 1 KG"));

        Assert.Equal(2, results.Count);
        Assert.Equal(53.69m, results.Single(r => r.Label.Contains("WELL")).Points[0].Price);
        Assert.Equal(49.74m, results.Single(r => r.Label.Contains("REGULAR")).Points[0].Price);
    }

    [Fact]
    public void Points_are_ordered_by_period_regardless_of_column_order()
    {
        // Every analytic assumes an ascending series.
        const string csv = """
            "Geolocation","Commodity","2025 March","2025 January","2025 February"
            "....Surigao del Sur","TOMATO, 1 KG",72.00,70.00,71.00
            """;

        PsaSeriesResult series = Assert.Single(PsaCsvReader.Parse(csv, Batch("TOMATO, 1 KG")));

        Assert.Equal(
            series.Points.Select(point => point.Period).OrderBy(period => period),
            series.Points.Select(point => point.Period));
    }

    [Fact]
    public void Multiple_years_are_read_across_the_full_header()
    {
        const string csv = """
            "Geolocation","Commodity","2018 January","2019 January","2026 August"
            "....Surigao del Sur","TOMATO, 1 KG",40.00,42.00,65.00
            """;

        PsaSeriesResult series = Assert.Single(PsaCsvReader.Parse(csv, Batch("TOMATO, 1 KG")));

        Assert.Equal(3, series.Points.Count);
        Assert.Equal(new DateOnly(2018, 1, 1), series.Points[0].Period);
        Assert.Equal(new DateOnly(2026, 8, 1), series.Points[2].Period);
    }

    [Fact]
    public void Label_matching_is_case_insensitive()
    {
        // PSA has varied label casing between releases; the wording is what is stable.
        const string csv = """
            "Geolocation","Commodity","2025 January"
            "....Surigao del Sur","tomato, 1 kg",60.00
            """;

        PsaSeriesResult series = Assert.Single(PsaCsvReader.Parse(csv, Batch("TOMATO, 1 KG")));

        Assert.Null(series.Problem);
    }

    [Fact]
    public void A_response_with_only_a_header_reports_a_problem()
    {
        const string csv = "\"Geolocation\",\"Commodity\",\"2025 January\"";

        PsaSeriesResult series = Assert.Single(PsaCsvReader.Parse(csv, Batch("TOMATO, 1 KG")));

        Assert.NotNull(series.Problem);
        Assert.Empty(series.Points);
    }

    [Fact]
    public void An_empty_response_reports_a_problem_rather_than_throwing()
    {
        PsaSeriesResult series = Assert.Single(PsaCsvReader.Parse(string.Empty, Batch("TOMATO, 1 KG")));

        Assert.NotNull(series.Problem);
    }

    [Theory]
    [InlineData("January", 1)]
    [InlineData("december", 12)]
    [InlineData("  March  ", 3)]
    public void MonthNumber_reads_an_english_month_name(string name, int expected)
    {
        Assert.Equal(expected, PsaCsvReader.MonthNumber(name));
    }

    [Theory]
    [InlineData("Annual")]
    [InlineData("Total")]
    [InlineData("")]
    public void MonthNumber_returns_null_for_anything_that_is_not_a_month(string name)
    {
        // This is the mechanism that excludes the Annual column, so it is asserted directly.
        Assert.Null(PsaCsvReader.MonthNumber(name));
    }
}
