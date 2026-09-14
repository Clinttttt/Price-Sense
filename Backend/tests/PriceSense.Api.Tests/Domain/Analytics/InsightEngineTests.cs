using PriceSense.Api.Domain.Analytics;

namespace PriceSense.Api.Tests.Domain.Analytics;

public sealed class InsightEngineTests
{
    private static IReadOnlyList<Insight> Generate(IReadOnlyList<PricePoint> points) =>
        InsightEngine.Generate(
            points,
            TrendAnalyzer.Analyze(points),
            VolatilityAnalyzer.Analyze(points),
            SeasonalityAnalyzer.Analyze(points),
            AnomalyDetector.Analyze(points),
            PricePressureAnalyzer.Analyze(points));

    private static Insight? Find(IReadOnlyList<Insight> insights, string code) =>
        insights.FirstOrDefault(insight => insight.Code == code);

    [Fact]
    public void An_empty_series_produces_no_insights()
    {
        Assert.Empty(Generate([]));
    }

    [Fact]
    public void Three_consecutive_increases_are_reported()
    {
        IReadOnlyList<Insight> insights = Generate(Series.Monthly(2024, 1, 100m, 90m, 95m, 100m, 106m));

        Insight insight = Assert.IsType<Insight>(Find(insights, "consecutive_increase"));

        Assert.Equal(InsightSeverity.Watch, insight.Severity);
        Assert.Contains("3", insight.Title);
        Assert.Equal("3", insight.Evidence["consecutiveMonths"]);
    }

    [Fact]
    public void Fewer_than_three_consecutive_increases_are_not_reported()
    {
        IReadOnlyList<Insight> insights = Generate(Series.Monthly(2024, 1, 100m, 90m, 95m, 100m));

        Assert.Null(Find(insights, "consecutive_increase"));
    }

    [Fact]
    public void Three_consecutive_decreases_are_reported()
    {
        IReadOnlyList<Insight> insights = Generate(Series.Monthly(2024, 1, 100m, 120m, 115m, 110m, 105m));

        Insight insight = Assert.IsType<Insight>(Find(insights, "consecutive_decrease"));

        Assert.Equal(InsightSeverity.Info, insight.Severity);
    }

    [Fact]
    public void A_period_high_is_an_alert()
    {
        IReadOnlyList<Insight> insights = Generate(Series.Monthly(2024, 1, 100m, 95m, 120m));

        Insight insight = Assert.IsType<Insight>(Find(insights, "new_period_high"));

        Assert.Equal(InsightSeverity.Alert, insight.Severity);
        Assert.Equal("3", insight.Evidence["observationCount"]);
    }

    [Fact]
    public void A_period_low_is_informational()
    {
        IReadOnlyList<Insight> insights = Generate(Series.Monthly(2024, 1, 100m, 120m, 80m));

        Insight insight = Assert.IsType<Insight>(Find(insights, "new_period_low"));

        Assert.Equal(InsightSeverity.Info, insight.Severity);
        Assert.Null(Find(insights, "new_period_high"));
    }

    [Fact]
    public void A_price_well_above_its_historical_average_is_reported()
    {
        // Average of 100,100,100,140 is 110; the latest 140 is 27.3% above it.
        IReadOnlyList<Insight> insights = Generate(Series.Monthly(2024, 1, 100m, 100m, 100m, 140m));

        Insight insight = Assert.IsType<Insight>(Find(insights, "above_multi_year_average"));

        Assert.Contains("above", insight.Detail);
        Assert.Equal("₱110.00", insight.Evidence["averagePrice"]);
    }

    [Fact]
    public void A_price_close_to_its_average_produces_no_comparison_insight()
    {
        // Within the 5% threshold, so neither the above nor the below rule fires.
        IReadOnlyList<Insight> insights = Generate(Series.Monthly(2024, 1, 100m, 101m, 100m, 101m));

        Assert.Null(Find(insights, "above_multi_year_average"));
        Assert.Null(Find(insights, "below_multi_year_average"));
    }

    [Fact]
    public void The_percentile_statement_requires_twelve_observations()
    {
        Assert.Null(Find(Generate(Series.Linear(2024, 1, 100m, 1m, 11)), "percentile_position"));
        Assert.NotNull(Find(Generate(Series.Linear(2024, 1, 100m, 1m, 12)), "percentile_position"));
    }

    [Fact]
    public void A_latest_anomaly_is_reported_as_an_alert()
    {
        IReadOnlyList<Insight> insights = Generate(Series.Monthly(
            2024, 1,
            100m, 101m, 102m, 103m, 104m, 105m, 106m, 107m, 108m, 109m, 110m, 154m));

        Insight insight = Assert.IsType<Insight>(Find(insights, "anomaly_detected"));

        Assert.Equal(InsightSeverity.Alert, insight.Severity);
        Assert.Equal("40.00", insight.Evidence["changePercent"]);
        Assert.Equal("3.5", insight.Evidence["threshold"]);
    }

    [Fact]
    public void An_anomaly_in_an_earlier_month_does_not_produce_a_latest_anomaly_insight()
    {
        // The spike is in the middle of the series, so the headline insight must not claim the
        // most recent month is abnormal.
        IReadOnlyList<Insight> insights = Generate(Series.Monthly(
            2024, 1,
            100m, 101m, 102m, 150m, 151m, 152m, 153m, 154m, 155m, 156m, 157m, 158m));

        Assert.Null(Find(insights, "anomaly_detected"));
    }

    [Fact]
    public void High_volatility_is_reported()
    {
        IReadOnlyList<Insight> insights = Generate(Series.Monthly(
            2024, 1, 100m, 130m, 100m, 130m, 100m, 130m, 100m, 130m));

        Insight insight = Assert.IsType<Insight>(Find(insights, "high_volatility"));

        Assert.Equal(InsightSeverity.Watch, insight.Severity);
        Assert.Contains("Very high", insight.Title);
        Assert.Contains("2", insight.Evidence["bands"]);
    }

    [Fact]
    public void Low_volatility_is_not_reported()
    {
        Assert.Null(Find(Generate(Series.Linear(2024, 1, 100m, 1m, 12)), "high_volatility"));
    }

    [Fact]
    public void Strong_upward_pressure_is_reported_with_its_drivers()
    {
        IReadOnlyList<Insight> insights = Generate(Series.Linear(2022, 1, 100m, 6m, 36));

        Insight insight = Assert.IsType<Insight>(Find(insights, "sustained_pressure"));

        Assert.Equal(InsightSeverity.Alert, insight.Severity);
        Assert.Equal("Strong Upward Pressure", insight.Evidence["classification"]);
    }

    [Fact]
    public void A_seasonal_peak_in_the_coming_month_is_reported()
    {
        // A December peak, with the series ending in November so December is next.
        var prices = new List<decimal>();

        for (int index = 0; index < 35; index++)
        {
            bool isDecember = (index % 12) + 1 == 12;
            prices.Add(isDecember ? 130m : 100m);
        }

        IReadOnlyList<Insight> insights = Generate(Series.Monthly(2022, 1, [.. prices]));

        Insight insight = Assert.IsType<Insight>(Find(insights, "seasonal_peak_ahead"));

        Assert.Equal("December", insight.Evidence["month"]);
        Assert.Equal(InsightSeverity.Watch, insight.Severity);
    }

    [Fact]
    public void Insights_are_ordered_with_the_most_severe_first()
    {
        IReadOnlyList<Insight> insights = Generate(Series.Monthly(
            2024, 1,
            100m, 101m, 102m, 103m, 104m, 105m, 106m, 107m, 108m, 109m, 110m, 154m));

        Assert.True(insights.Count > 1);
        Assert.Equal(
            insights.Select(insight => insight.Severity).OrderByDescending(severity => severity),
            insights.Select(insight => insight.Severity));
    }

    [Fact]
    public void Every_insight_carries_traceable_evidence()
    {
        IReadOnlyList<Insight> insights = Generate(Series.Monthly(
            2024, 1,
            100m, 101m, 102m, 103m, 104m, 105m, 106m, 107m, 108m, 109m, 110m, 154m));

        Assert.NotEmpty(insights);
        Assert.All(insights, insight =>
        {
            Assert.False(string.IsNullOrWhiteSpace(insight.Code));
            Assert.False(string.IsNullOrWhiteSpace(insight.Title));
            Assert.False(string.IsNullOrWhiteSpace(insight.Detail));
            Assert.NotEmpty(insight.Evidence);
        });
    }

    [Fact]
    public void The_same_data_always_produces_the_same_insights()
    {
        // The reproducibility claim the whole platform rests on.
        PricePoint[] points = Series.Monthly(
            2024, 1, 100m, 104m, 99m, 108m, 112m, 110m, 118m, 121m, 119m, 126m, 131m, 129m);

        IReadOnlyList<Insight> first = Generate(points);
        IReadOnlyList<Insight> second = Generate(points);

        Assert.Equal(
            first.Select(insight => (insight.Code, insight.Title, insight.Detail)),
            second.Select(insight => (insight.Code, insight.Title, insight.Detail)));
    }
}
