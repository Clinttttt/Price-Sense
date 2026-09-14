using PriceSense.Api.Domain.Analytics;

namespace PriceSense.Api.Tests.Domain.Analytics;

public sealed class PricePressureAnalyzerTests
{
    [Fact]
    public void Analyze_is_insufficient_for_a_single_observation()
    {
        PricePressureResult result = PricePressureAnalyzer.Analyze(Series.Monthly(2024, 1, 100m));

        Assert.False(result.HasResult);
        Assert.Null(result.Score);
        Assert.Null(result.Classification);
    }

    [Fact]
    public void Analyze_produces_a_result_at_the_gate()
    {
        PricePressureResult result = PricePressureAnalyzer.Analyze(Series.Monthly(2024, 1, 100m, 102m));

        Assert.True(result.HasResult);
        Assert.Equal(AnalyticsGates.PricePressure, result.RequiredObservations);
        Assert.NotNull(result.Score);
        Assert.NotNull(result.Classification);
    }

    /// <summary>
    /// Weights are renormalised over the components that exist. Treating a missing component as zero
    /// would drag every short series towards Stable and hide real movement.
    /// </summary>
    [Fact]
    public void Missing_components_are_excluded_from_the_weighting_rather_than_treated_as_zero()
    {
        // Three months: month-over-month and 3-month momentum are available; year-over-year,
        // seasonality and volatility are not.
        PricePressureResult result = PricePressureAnalyzer.Analyze(Series.Monthly(2024, 1, 100m, 102m, 104m));

        Assert.True(result.HasResult);
        Assert.Equal(3, result.UnavailableComponents.Count);

        // MoM = (104 - 102) / 102 = 1.9608% -> 1.9608 / 5 = 0.392
        // Momentum = 104 / ((100+102+104)/3) - 1 = 104/102 - 1 = 1.9608% -> 0.392
        // Both normalised values are identical, so the weighted mean is 0.392 * 100 = 39.2
        // regardless of the 30:25 split between them.
        Assert.Equal(39.2d, result.Score!.Value, 1);
        Assert.Equal(PressureClassification.StrongUpward, result.Classification);

        PressureComponent mom = result.Components.Single(component => component.Key == "month_over_month");
        Assert.True(mom.IsAvailable);
        Assert.Equal(1.96d, mom.RawValue!.Value, 2);
        Assert.Equal(0.392d, mom.Normalized!.Value, 3);
    }

    [Fact]
    public void Every_component_is_published_even_when_unavailable()
    {
        // The rubric must always be inspectable, so unavailable components are listed rather than
        // silently dropped from the response.
        PricePressureResult result = PricePressureAnalyzer.Analyze(Series.Monthly(2024, 1, 100m, 102m, 104m));

        Assert.Equal(5, result.Components.Count);
        Assert.All(result.Components, component =>
        {
            Assert.False(string.IsNullOrWhiteSpace(component.Label));
            Assert.False(string.IsNullOrWhiteSpace(component.Explanation));
        });

        Assert.Equal(
            100d,
            result.Components.Sum(component => component.Weight),
            10);
    }

    [Fact]
    public void A_long_stable_series_has_every_component_available()
    {
        // Three full years of data satisfies every gate, including seasonality.
        PricePressureResult result = PricePressureAnalyzer.Analyze(Series.Flat(2022, 1, 100m, 36));

        Assert.True(result.HasResult);
        Assert.All(result.Components, component => Assert.True(component.IsAvailable));
        Assert.Empty(result.UnavailableComponents);
        Assert.Equal(PressureClassification.Stable, result.Classification);
        Assert.Equal(0d, result.Score!.Value, 10);
    }

    [Fact]
    public void A_falling_series_reports_declining_pressure()
    {
        PricePressureResult result = PricePressureAnalyzer.Analyze(
            Series.Linear(2022, 1, 200m, -3m, 36));

        Assert.True(result.HasResult);
        Assert.True(result.Score < PricePressureAnalyzer.DecliningUpperBound);
        Assert.Equal(PressureClassification.Declining, result.Classification);
    }

    [Fact]
    public void A_steadily_climbing_series_reports_upward_pressure()
    {
        PricePressureResult result = PricePressureAnalyzer.Analyze(
            Series.Linear(2022, 1, 100m, 2m, 36));

        Assert.True(result.HasResult);
        Assert.True(result.Score > PricePressureAnalyzer.StableUpperBound);
        Assert.True(
            result.Classification is PressureClassification.ModerateUpward
                or PressureClassification.StrongUpward,
            $"Expected upward pressure but got {result.Classification}.");
    }

    [Fact]
    public void The_volatility_component_never_contributes_downward_pressure()
    {
        // Instability raises the chance of further movement; it is not evidence of a fall, so the
        // component is clamped to 0..1 rather than -1..1.
        PricePressureResult result = PricePressureAnalyzer.Analyze(
            Series.Monthly(2022, 1, 100m, 130m, 100m, 130m, 100m, 130m, 100m, 130m));

        PressureComponent volatility = result.Components.Single(component => component.Key == "volatility");

        Assert.True(volatility.IsAvailable);
        Assert.True(volatility.Normalized >= 0d);
    }

    [Theory]
    // Both sides of every published band edge.
    [InlineData(-100d, PressureClassification.Declining)]
    [InlineData(-10.01d, PressureClassification.Declining)]
    [InlineData(-10d, PressureClassification.Stable)]
    [InlineData(0d, PressureClassification.Stable)]
    [InlineData(10d, PressureClassification.Stable)]
    [InlineData(10.01d, PressureClassification.ModerateUpward)]
    [InlineData(35d, PressureClassification.ModerateUpward)]
    [InlineData(35.01d, PressureClassification.StrongUpward)]
    [InlineData(100d, PressureClassification.StrongUpward)]
    public void Classify_matches_the_published_bands(double score, PressureClassification expected)
    {
        Assert.Equal(expected, PricePressureAnalyzer.Classify(score));
    }

    [Fact]
    public void Normalisation_clamps_an_extreme_move_to_the_full_scale()
    {
        // A 500% month must not produce a score above 100.
        PricePressureResult result = PricePressureAnalyzer.Analyze(Series.Monthly(2024, 1, 100m, 600m));

        Assert.True(result.HasResult);
        Assert.True(result.Score <= 100d);

        PressureComponent mom = result.Components.Single(component => component.Key == "month_over_month");
        Assert.Equal(1d, mom.Normalized!.Value, 10);
    }

    [Fact]
    public void Analyze_is_deterministic()
    {
        PricePoint[] points = Series.Linear(2022, 1, 100m, 1.5m, 30);

        PricePressureResult first = PricePressureAnalyzer.Analyze(points);
        PricePressureResult second = PricePressureAnalyzer.Analyze(points);

        Assert.Equal(first.Score, second.Score);
        Assert.Equal(first.Classification, second.Classification);
    }
}
