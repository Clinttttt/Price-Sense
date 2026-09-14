using PriceSense.Api.Domain.Analytics;

namespace PriceSense.Api.Tests.Domain.Analytics;

public sealed class TrendAnalyzerTests
{
    [Fact]
    public void Analyze_returns_null_for_an_empty_series()
    {
        Assert.Null(TrendAnalyzer.Analyze([]));
    }

    [Fact]
    public void Analyze_computes_the_documented_statistics()
    {
        // Jan-Jun 2024: 100, 102, 104, 106, 108, 110.
        TrendStatistics trend = TrendAnalyzer.Analyze(
            Series.Monthly(2024, 1, 100m, 102m, 104m, 106m, 108m, 110m))!;

        Assert.Equal(6, trend.ObservationCount);
        Assert.Equal(new DateOnly(2024, 1, 1), trend.FirstPeriod);
        Assert.Equal(new DateOnly(2024, 6, 1), trend.LatestPeriod);
        Assert.Equal(110m, trend.LatestPrice);

        // (110 - 108) / 108 = 1.8518...%, rounded to 1.85
        Assert.Equal(108m, trend.PreviousPeriodPrice);
        Assert.Equal(1.85d, trend.MonthOverMonthPercent!.Value, 10);

        // 630 / 6 = 105; median of 104 and 106 = 105
        Assert.Equal(105m, trend.AveragePrice);
        Assert.Equal(105m, trend.MedianPrice);

        Assert.Equal(100m, trend.MinimumPrice);
        Assert.Equal(new DateOnly(2024, 1, 1), trend.MinimumPeriod);
        Assert.Equal(110m, trend.MaximumPrice);
        Assert.Equal(new DateOnly(2024, 6, 1), trend.MaximumPeriod);

        // (106 + 108 + 110) / 3 = 108
        Assert.Equal(108m, trend.RollingAverage3);
        Assert.Equal(105m, trend.RollingAverage6);
        Assert.Null(trend.RollingAverage12);

        // The latest price is the maximum, so it is at or above 100% of the series.
        Assert.Equal(100d, trend.PercentileRank, 10);
    }

    [Fact]
    public void MonthOverMonth_is_null_when_the_preceding_month_is_missing()
    {
        // February then April: comparing April against February would silently misreport a
        // two-month move as one month's change.
        PricePoint[] points =
        [
            new(new DateOnly(2024, 1, 1), 100m),
            new(new DateOnly(2024, 2, 1), 102m),
            new(new DateOnly(2024, 4, 1), 130m)
        ];

        TrendStatistics trend = TrendAnalyzer.Analyze(points)!;

        Assert.Null(trend.PreviousPeriodPrice);
        Assert.Null(trend.MonthOverMonthPercent);
    }

    [Fact]
    public void YearOverYear_compares_against_the_same_calendar_month()
    {
        // Jan 2023 = 100, flat through Dec 2023, Jan 2024 = 110 -> +10%.
        var prices = new List<decimal>();
        prices.AddRange(Enumerable.Repeat(100m, 12));
        prices.Add(110m);

        TrendStatistics trend = TrendAnalyzer.Analyze(Series.Monthly(2023, 1, [.. prices]))!;

        Assert.Equal(100m, trend.SameMonthLastYearPrice);
        Assert.Equal(10d, trend.YearOverYearPercent!.Value, 10);
    }

    [Fact]
    public void YearOverYear_is_null_when_the_same_month_last_year_is_absent()
    {
        TrendStatistics trend = TrendAnalyzer.Analyze(
            Series.Monthly(2024, 1, 100m, 102m, 104m))!;

        Assert.Null(trend.SameMonthLastYearPrice);
        Assert.Null(trend.YearOverYearPercent);
    }

    [Fact]
    public void ThreeMonthTrend_is_Unknown_below_the_gate()
    {
        TrendStatistics trend = TrendAnalyzer.Analyze(Series.Monthly(2024, 1, 100m, 102m))!;

        Assert.Equal(AnalyticsGates.TrendDirection, 3);
        Assert.Equal(TrendDirection.Unknown, trend.ThreeMonthTrend);
        Assert.Null(trend.ThreeMonthSlopePercentPerMonth);
    }

    [Fact]
    public void ThreeMonthTrend_is_resolved_at_the_gate()
    {
        TrendStatistics trend = TrendAnalyzer.Analyze(Series.Monthly(2024, 1, 100m, 102m, 104m))!;

        Assert.NotEqual(TrendDirection.Unknown, trend.ThreeMonthTrend);
        Assert.NotNull(trend.ThreeMonthSlopePercentPerMonth);
    }

    [Fact]
    public void ThreeMonthTrend_is_Upward_for_a_rising_window()
    {
        // Window 106, 108, 110: slope 2 per month on a mean of 108 = +1.85%/month.
        TrendStatistics trend = TrendAnalyzer.Analyze(
            Series.Monthly(2024, 1, 100m, 102m, 104m, 106m, 108m, 110m))!;

        Assert.Equal(TrendDirection.Upward, trend.ThreeMonthTrend);
        Assert.Equal(1.85d, trend.ThreeMonthSlopePercentPerMonth!.Value, 10);
    }

    [Fact]
    public void ThreeMonthTrend_is_Downward_for_a_falling_window()
    {
        TrendStatistics trend = TrendAnalyzer.Analyze(Series.Monthly(2024, 1, 110m, 108m, 106m))!;

        Assert.Equal(TrendDirection.Downward, trend.ThreeMonthTrend);
        Assert.Equal(-1.85d, trend.ThreeMonthSlopePercentPerMonth!.Value, 10);
    }

    [Fact]
    public void ThreeMonthTrend_is_Flat_for_an_unchanged_window()
    {
        TrendStatistics trend = TrendAnalyzer.Analyze(Series.Flat(2024, 1, 100m, 3))!;

        Assert.Equal(TrendDirection.Flat, trend.ThreeMonthTrend);
        Assert.Equal(0d, trend.ThreeMonthSlopePercentPerMonth!.Value, 10);
    }

    [Fact]
    public void ThreeMonthTrend_treats_movement_inside_the_dead_band_as_Flat()
    {
        // Slope 2 per month on a mean of 1002 = +0.1996%/month, inside the 0.5% dead-band.
        // Without the band this rounding-scale drift would be reported as a real upward trend.
        TrendStatistics trend = TrendAnalyzer.Analyze(Series.Monthly(2024, 1, 1000m, 1002m, 1004m))!;

        Assert.Equal(TrendDirection.Flat, trend.ThreeMonthTrend);
        Assert.True(trend.ThreeMonthSlopePercentPerMonth!.Value is > 0d and < TrendAnalyzer.FlatSlopeThresholdPercent);
    }

    [Fact]
    public void PercentileRank_places_the_latest_price_within_its_own_history()
    {
        // Latest is 105; values at or below it are 100, 105, 105 -> wait, series is 100,110,105:
        // at or below 105 are 100 and 105 = 2 of 3 = 66.7%.
        TrendStatistics trend = TrendAnalyzer.Analyze(Series.Monthly(2024, 1, 100m, 110m, 105m))!;

        Assert.Equal(66.7d, trend.PercentileRank, 1);
    }

    [Fact]
    public void Analyze_handles_a_single_observation()
    {
        TrendStatistics trend = TrendAnalyzer.Analyze(Series.Monthly(2024, 5, 42m))!;

        Assert.Equal(1, trend.ObservationCount);
        Assert.Equal(42m, trend.LatestPrice);
        Assert.Equal(42m, trend.AveragePrice);
        Assert.Null(trend.MonthOverMonthPercent);
        Assert.Null(trend.RollingAverage3);
        Assert.Equal(TrendDirection.Unknown, trend.ThreeMonthTrend);
    }

    [Fact]
    public void Analyze_orders_an_unordered_input()
    {
        PricePoint[] unordered =
        [
            new(new DateOnly(2024, 3, 1), 104m),
            new(new DateOnly(2024, 1, 1), 100m),
            new(new DateOnly(2024, 2, 1), 102m)
        ];

        TrendStatistics trend = TrendAnalyzer.Analyze(unordered)!;

        Assert.Equal(new DateOnly(2024, 3, 1), trend.LatestPeriod);
        Assert.Equal(104m, trend.LatestPrice);
    }
}
