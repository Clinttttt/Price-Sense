using PriceSense.Api.Domain.Analytics;

namespace PriceSense.Api.Tests.Domain.Analytics;

public sealed class PriceIndexTests
{
    private static Dictionary<int, IReadOnlyList<PricePoint>> Series(
        params (int CommodityId, decimal[] Prices)[] entries)
    {
        var result = new Dictionary<int, IReadOnlyList<PricePoint>>();

        foreach ((int commodityId, decimal[] prices) in entries)
        {
            result[commodityId] = Domain.Analytics.Series.Monthly(2024, 1, prices);
        }

        return result;
    }

    [Fact]
    public void An_empty_set_produces_no_index()
    {
        Assert.Empty(PriceIndex.Build(new Dictionary<int, IReadOnlyList<PricePoint>>()));
    }

    [Fact]
    public void Below_the_commodity_minimum_no_index_is_published()
    {
        // Two commodities is not a basket.
        var series = Series((1, [100m, 110m]), (2, [50m, 55m]));

        Assert.Equal(3, PriceIndex.MinimumCommodities);
        Assert.Empty(PriceIndex.Build(series));
    }

    [Fact]
    public void The_base_period_is_one_hundred()
    {
        var series = Series((1, [100m, 110m]), (2, [50m, 55m]), (3, [200m, 220m]));

        IReadOnlyList<IndexValue> index = PriceIndex.Build(series);

        Assert.Equal(100d, index[0].Index, 6);
        Assert.Equal(new DateOnly(2024, 1, 1), index[0].Period);
    }

    [Fact]
    public void A_uniform_ten_percent_rise_gives_an_index_of_one_hundred_and_ten()
    {
        // Every commodity up 10%: 110, 110, 110 averaged is 110.
        var series = Series((1, [100m, 110m]), (2, [50m, 55m]), (3, [200m, 220m]));

        IReadOnlyList<IndexValue> index = PriceIndex.Build(series);

        Assert.Equal(110d, index[1].Index, 6);
    }

    /// <summary>
    /// The reason relatives are averaged rather than prices. A mean of raw prices would be dominated by
    /// the expensive item; averaging relatives gives each commodity equal say.
    /// </summary>
    [Fact]
    public void An_expensive_commodity_does_not_dominate_the_index()
    {
        // The cheap items double; the expensive one is unchanged.
        // Relatives are 200, 200, 100 -> index 166.67.
        // A mean of raw prices would move from (5 + 10 + 1000)/3 to (10 + 20 + 1000)/3, barely 1%.
        var series = Series((1, [5m, 10m]), (2, [10m, 20m]), (3, [1000m, 1000m]));

        IReadOnlyList<IndexValue> index = PriceIndex.Build(series);

        Assert.Equal(166.67d, index[1].Index, 2);
    }

    [Fact]
    public void A_mixed_basket_averages_its_relatives()
    {
        // Relatives 120, 90, 105 -> (120 + 90 + 105) / 3 = 105.
        var series = Series((1, [100m, 120m]), (2, [100m, 90m]), (3, [100m, 105m]));

        IReadOnlyList<IndexValue> index = PriceIndex.Build(series);

        Assert.Equal(105d, index[1].Index, 6);
    }

    [Fact]
    public void A_commodity_missing_from_the_base_period_never_contributes()
    {
        // Commodity 4 appears only later. Including it would change the basket mid-series, so the
        // index would no longer be a like-for-like comparison.
        var series = new Dictionary<int, IReadOnlyList<PricePoint>>
        {
            [1] = Domain.Analytics.Series.Monthly(2024, 1, 100m, 110m),
            [2] = Domain.Analytics.Series.Monthly(2024, 1, 100m, 110m),
            [3] = Domain.Analytics.Series.Monthly(2024, 1, 100m, 110m),
            [4] = Domain.Analytics.Series.Monthly(2024, 2, 999m)
        };

        IReadOnlyList<IndexValue> index = PriceIndex.Build(series);

        // Still three contributors in February, and still exactly 110.
        Assert.Equal(3, index[1].CommodityCount);
        Assert.Equal(110d, index[1].Index, 6);
    }

    [Fact]
    public void A_period_with_too_few_contributors_is_omitted_rather_than_estimated()
    {
        // March has only one commodity reporting, so no index is published for it.
        var series = new Dictionary<int, IReadOnlyList<PricePoint>>
        {
            [1] = Domain.Analytics.Series.Monthly(2024, 1, 100m, 110m, 120m),
            [2] = Domain.Analytics.Series.Monthly(2024, 1, 100m, 110m),
            [3] = Domain.Analytics.Series.Monthly(2024, 1, 100m, 110m)
        };

        IReadOnlyList<IndexValue> index = PriceIndex.Build(series);

        Assert.Equal(2, index.Count);
        Assert.DoesNotContain(index, value => value.Period == new DateOnly(2024, 3, 1));
    }

    [Fact]
    public void The_base_is_the_first_period_that_has_enough_commodities()
    {
        // January has one commodity; February has three. February must be the base, or the two later
        // commodities would be excluded from the whole index.
        var series = new Dictionary<int, IReadOnlyList<PricePoint>>
        {
            [1] = Domain.Analytics.Series.Monthly(2024, 1, 90m, 100m, 110m),
            [2] = Domain.Analytics.Series.Monthly(2024, 2, 100m, 110m),
            [3] = Domain.Analytics.Series.Monthly(2024, 2, 100m, 110m)
        };

        IReadOnlyList<IndexValue> index = PriceIndex.Build(series);

        Assert.Equal(new DateOnly(2024, 2, 1), index[0].Period);
        Assert.Equal(100d, index[0].Index, 6);
        Assert.Equal(3, index[0].CommodityCount);
        Assert.Equal(110d, index[1].Index, 6);
    }

    [Fact]
    public void Periods_are_ascending()
    {
        var series = Series((1, [100m, 110m, 120m]), (2, [50m, 55m, 60m]), (3, [10m, 11m, 12m]));

        IReadOnlyList<IndexValue> index = PriceIndex.Build(series);

        Assert.Equal(
            index.Select(value => value.Period).OrderBy(period => period),
            index.Select(value => value.Period));
    }

    [Fact]
    public void BasePeriodOf_reports_the_anchor_or_null()
    {
        var series = Series((1, [100m, 110m]), (2, [50m, 55m]), (3, [200m, 220m]));

        Assert.Equal(new DateOnly(2024, 1, 1), PriceIndex.BasePeriodOf(PriceIndex.Build(series)));
        Assert.Null(PriceIndex.BasePeriodOf([]));
    }

    [Fact]
    public void TotalChangePercent_measures_first_to_last()
    {
        var series = Series((1, [100m, 125m]), (2, [100m, 125m]), (3, [100m, 125m]));

        Assert.Equal(25d, PriceIndex.TotalChangePercent(PriceIndex.Build(series))!.Value, 6);
    }

    [Fact]
    public void TotalChangePercent_is_null_for_a_single_period()
    {
        var series = Series((1, [100m]), (2, [100m]), (3, [100m]));

        Assert.Null(PriceIndex.TotalChangePercent(PriceIndex.Build(series)));
    }

    /// <summary>
    /// The reason a headline figure must be a same-month comparison.
    /// </summary>
    /// <remarks>
    /// This series rises steadily year on year but has a strong January peak. Comparing the January base
    /// to the August latest reports a <em>fall</em>, while August against August correctly reports a
    /// rise. Quoting the first figure would have the platform contradict its own seasonality warning.
    /// </remarks>
    [Fact]
    public void YearOnYearChange_avoids_the_seasonal_error_that_base_to_latest_makes()
    {
        // Two Januaries at a seasonal peak, two Augusts in the trough, with an underlying rise.
        var series = new Dictionary<int, IReadOnlyList<PricePoint>>();

        for (var commodity = 1; commodity <= 3; commodity++)
        {
            var points = new List<PricePoint>();

            for (var month = 0; month < 20; month++)
            {
                var period = new DateOnly(2024, 1, 1).AddMonths(month);

                // 1% per month underlying rise, and January priced 30% above the trough.
                decimal level = 100m * (decimal)Math.Pow(1.01d, month);
                decimal seasonal = period.Month == 1 ? 1.30m : 1.00m;

                points.Add(new PricePoint(period, level * seasonal));
            }

            series[commodity] = points;
        }

        IReadOnlyList<IndexValue> index = PriceIndex.Build(series);

        // Base is January 2024 (a peak); latest is August 2025 (a trough).
        Assert.Equal(new DateOnly(2024, 1, 1), index[0].Period);
        Assert.Equal(new DateOnly(2025, 8, 1), index[^1].Period);

        // The contaminated figure reports a fall despite a sustained rise.
        Assert.True(PriceIndex.TotalChangePercent(index) < 0d);

        // The same-month figure correctly reports roughly twelve months of 1% compounding.
        double? yearOnYear = PriceIndex.YearOnYearChangePercent(index);
        Assert.NotNull(yearOnYear);
        Assert.Equal(12.68d, yearOnYear!.Value, 1);
    }

    [Fact]
    public void YearOnYearChange_measures_the_same_calendar_month()
    {
        // 24 months of a uniform 1% monthly rise, no seasonality.
        var series = new Dictionary<int, IReadOnlyList<PricePoint>>();

        for (var commodity = 1; commodity <= 3; commodity++)
        {
            series[commodity] =
            [
                .. Enumerable.Range(0, 24).Select(month => new PricePoint(
                    new DateOnly(2024, 1, 1).AddMonths(month),
                    100m * (decimal)Math.Pow(1.01d, month)))
            ];
        }

        // 1.01^12 - 1 = 12.68%.
        Assert.Equal(12.68d, PriceIndex.YearOnYearChangePercent(PriceIndex.Build(series))!.Value, 1);
    }

    [Fact]
    public void YearOnYearChange_is_null_when_the_same_month_last_year_is_absent()
    {
        // Six months only: there is no figure a year earlier, and a nearby month must not be
        // substituted, because that would reintroduce the seasonal error.
        var series = Series((1, [100m, 101m, 102m, 103m, 104m, 105m]),
                            (2, [100m, 101m, 102m, 103m, 104m, 105m]),
                            (3, [100m, 101m, 102m, 103m, 104m, 105m]));

        Assert.Null(PriceIndex.YearOnYearChangePercent(PriceIndex.Build(series)));
    }

    [Fact]
    public void YearOnYearChange_is_null_for_an_empty_index()
    {
        Assert.Null(PriceIndex.YearOnYearChangePercent([]));
    }

    [Fact]
    public void A_zero_base_price_is_skipped_rather_than_dividing_by_zero()
    {
        var series = new Dictionary<int, IReadOnlyList<PricePoint>>
        {
            [1] = [new PricePoint(new DateOnly(2024, 1, 1), 0m), new PricePoint(new DateOnly(2024, 2, 1), 10m)],
            [2] = Domain.Analytics.Series.Monthly(2024, 1, 100m, 110m),
            [3] = Domain.Analytics.Series.Monthly(2024, 1, 100m, 110m),
            [4] = Domain.Analytics.Series.Monthly(2024, 1, 100m, 110m)
        };

        IReadOnlyList<IndexValue> index = PriceIndex.Build(series);

        Assert.Equal(3, index[1].CommodityCount);
        Assert.Equal(110d, index[1].Index, 6);
    }
}
