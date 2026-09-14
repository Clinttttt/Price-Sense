using PriceSense.Api.Domain.Analytics;

namespace PriceSense.Api.Tests.Domain.Analytics;

public sealed class SeriesMathTests
{
    [Fact]
    public void Normalize_orders_by_period()
    {
        PricePoint[] unordered =
        [
            new(new DateOnly(2024, 3, 1), 103m),
            new(new DateOnly(2024, 1, 1), 101m),
            new(new DateOnly(2024, 2, 1), 102m)
        ];

        IReadOnlyList<PricePoint> normalized = SeriesMath.Normalize(unordered);

        Assert.Equal([101m, 102m, 103m], normalized.Select(point => point.Price));
    }

    [Fact]
    public void Normalize_collapses_a_duplicate_period_to_its_last_value()
    {
        PricePoint[] duplicated =
        [
            new(new DateOnly(2024, 1, 1), 100m),
            new(new DateOnly(2024, 1, 1), 105m)
        ];

        IReadOnlyList<PricePoint> normalized = SeriesMath.Normalize(duplicated);

        Assert.Single(normalized);
        Assert.Equal(105m, normalized[0].Price);
    }

    [Fact]
    public void MonthOverMonthReturns_computes_percent_change_between_adjacent_months()
    {
        PricePoint[] points = Series.Monthly(2024, 1, 100m, 110m, 99m);

        IReadOnlyList<PeriodReturn> returns = SeriesMath.MonthOverMonthReturns(points);

        Assert.Equal(2, returns.Count);
        // (110 - 100) / 100 = +10%
        Assert.Equal(10d, returns[0].ChangePercent, 10);
        // (99 - 110) / 110 = -10%
        Assert.Equal(-10d, returns[1].ChangePercent, 10);
    }

    [Fact]
    public void MonthOverMonthReturns_never_bridges_a_gap()
    {
        // January, February, then April: the March-to-April step does not exist, and treating
        // February-to-April as one month's change would inflate volatility and invent anomalies.
        PricePoint[] points =
        [
            new(new DateOnly(2024, 1, 1), 100m),
            new(new DateOnly(2024, 2, 1), 102m),
            new(new DateOnly(2024, 4, 1), 130m)
        ];

        IReadOnlyList<PeriodReturn> returns = SeriesMath.MonthOverMonthReturns(points);

        Assert.Single(returns);
        Assert.Equal(new DateOnly(2024, 2, 1), returns[0].Period);
    }

    [Fact]
    public void MonthOverMonthReturns_of_a_single_point_is_empty()
    {
        Assert.Empty(SeriesMath.MonthOverMonthReturns(Series.Monthly(2024, 1, 100m)));
    }

    [Fact]
    public void TrailingAverage_averages_the_last_window_observations()
    {
        PricePoint[] points = Series.Monthly(2024, 1, 100m, 200m, 300m, 400m);

        // (200 + 300 + 400) / 3 = 300
        Assert.Equal(300m, SeriesMath.TrailingAverage(points, 3));
    }

    [Fact]
    public void TrailingAverage_returns_null_when_the_window_is_not_full()
    {
        // No partial windows and no padding: three observations cannot produce a 12-month average.
        Assert.Null(SeriesMath.TrailingAverage(Series.Monthly(2024, 1, 100m, 200m, 300m), 12));
    }

    [Fact]
    public void PercentChange_returns_null_for_a_missing_baseline()
    {
        Assert.Null(SeriesMath.PercentChange(null, 100m));
    }

    [Fact]
    public void PercentChange_returns_null_for_a_zero_baseline()
    {
        Assert.Null(SeriesMath.PercentChange(0m, 100m));
    }

    [Fact]
    public void PercentChange_computes_a_signed_percentage()
    {
        Assert.Equal(25d, SeriesMath.PercentChange(80m, 100m)!.Value, 10);
        Assert.Equal(-20d, SeriesMath.PercentChange(100m, 80m)!.Value, 10);
    }
}
