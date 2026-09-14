using PriceSense.Api.Domain.Analytics;

namespace PriceSense.Api.Tests.Domain.Analytics;

public sealed class ForecasterTests
{
    [Fact]
    public void Forecast_is_insufficient_one_observation_below_the_gate()
    {
        ForecastResult result = Forecaster.Forecast(Series.Linear(2024, 1, 100m, 1m, 5));

        Assert.False(result.HasResult);
        Assert.Equal(5, result.ObservationCount);
        Assert.Equal(AnalyticsGates.Forecast, result.RequiredObservations);
        Assert.Empty(result.Points);
        Assert.Null(result.SelectedMethod);
    }

    [Fact]
    public void Forecast_produces_a_result_at_the_gate()
    {
        ForecastResult result = Forecaster.Forecast(Series.Linear(2024, 1, 100m, 1m, 6));

        Assert.True(result.HasResult);
        Assert.NotNull(result.SelectedMethod);
        Assert.NotEmpty(result.Points);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 1)]
    [InlineData(3, 3)]
    [InlineData(10, 3)]
    public void Horizon_is_clamped_to_one_through_three(int requested, int expected)
    {
        ForecastResult result = Forecaster.Forecast(Series.Linear(2024, 1, 100m, 1m, 12), requested);

        Assert.Equal(expected, result.Horizon);
        Assert.Equal(expected, result.Points.Count);
    }

    [Fact]
    public void OneStepAhead_simple_moving_average_averages_the_last_three()
    {
        // (100 + 200 + 300) / 3 = 200
        Assert.Equal(200m, Forecaster.OneStepAhead(
            [50m, 100m, 200m, 300m],
            ForecastMethod.SimpleMovingAverage));
    }

    [Fact]
    public void OneStepAhead_weighted_moving_average_applies_three_two_one()
    {
        // (3*300 + 2*200 + 100) / 6 = 1400 / 6 = 233.333...
        decimal actual = Forecaster.OneStepAhead(
            [100m, 200m, 300m],
            ForecastMethod.WeightedMovingAverage);

        Assert.Equal(1400m / 6m, actual);
    }

    [Fact]
    public void OneStepAhead_exponential_smoothing_uses_alpha_of_three_tenths()
    {
        // level = 100
        // 0.3*200 + 0.7*100 = 130
        // 0.3*300 + 0.7*130 = 181
        Assert.Equal(181m, Forecaster.OneStepAhead(
            [100m, 200m, 300m],
            ForecastMethod.ExponentialSmoothing));
    }

    [Fact]
    public void OneStepAhead_linear_trend_extrapolates_the_fitted_line()
    {
        // y = 100 + 2x fitted on x = 0,1,2; the next index is x = 3, giving 106.
        Assert.Equal(106m, Forecaster.OneStepAhead(
            [100m, 102m, 104m],
            ForecastMethod.LinearTrend));
    }

    [Fact]
    public void OneStepAhead_linear_trend_never_projects_a_negative_price()
    {
        // A steep decline extrapolated far enough would cross zero; a price cannot.
        decimal actual = Forecaster.OneStepAhead(
            [100m, 70m, 40m, 10m],
            ForecastMethod.LinearTrend);

        Assert.True(actual >= 0m);
    }

    /// <summary>
    /// On a perfect straight line the linear trend has zero backtest error while every averaging
    /// method lags behind, so selection must land on the linear trend. This is what proves the method
    /// is chosen by measured accuracy rather than assumed.
    /// </summary>
    [Fact]
    public void The_method_with_the_lowest_backtest_error_is_selected()
    {
        ForecastResult result = Forecaster.Forecast(Series.Linear(2024, 1, 100m, 1m, 12), horizon: 3);

        Assert.Equal(ForecastMethod.LinearTrend, result.SelectedMethod);

        MethodAccuracy linear = result.Accuracy.Single(item => item.Method == ForecastMethod.LinearTrend);
        Assert.Equal(0d, linear.MeanAbsolutePercentageError!.Value, 6);
        Assert.True(linear.IsSelected);

        MethodAccuracy simple = result.Accuracy.Single(item => item.Method == ForecastMethod.SimpleMovingAverage);
        Assert.True(simple.MeanAbsolutePercentageError > 0d);
        Assert.False(simple.IsSelected);
    }

    [Fact]
    public void A_perfect_line_is_projected_exactly()
    {
        // Series ends at 111 in December; the line continues 112, 113, 114.
        ForecastResult result = Forecaster.Forecast(Series.Linear(2024, 1, 100m, 1m, 12), horizon: 3);

        Assert.Equal(112m, result.Points[0].Projected);
        Assert.Equal(113m, result.Points[1].Projected);
        Assert.Equal(114m, result.Points[2].Projected);

        Assert.Equal(new DateOnly(2025, 1, 1), result.Points[0].Period);
        Assert.Equal(new DateOnly(2025, 2, 1), result.Points[1].Period);
        Assert.Equal(new DateOnly(2025, 3, 1), result.Points[2].Period);
    }

    [Fact]
    public void Selection_is_deterministic_when_methods_tie()
    {
        // Every method predicts a flat series perfectly, so the tie-break must be stable rather
        // than dependent on dictionary or LINQ ordering.
        ForecastResult first = Forecaster.Forecast(Series.Flat(2024, 1, 100m, 12));
        ForecastResult second = Forecaster.Forecast(Series.Flat(2024, 1, 100m, 12));

        Assert.Equal(ForecastMethod.SimpleMovingAverage, first.SelectedMethod);
        Assert.Equal(first.SelectedMethod, second.SelectedMethod);
        Assert.Equal(100m, first.Points[0].Projected);
    }

    [Fact]
    public void Exactly_one_method_is_marked_selected()
    {
        ForecastResult result = Forecaster.Forecast(Series.Linear(2024, 1, 100m, 2m, 18));

        Assert.Single(result.Accuracy, item => item.IsSelected);
        Assert.Equal(result.SelectedMethod, result.Accuracy.Single(item => item.IsSelected).Method);
    }

    [Fact]
    public void Every_method_appears_in_the_accuracy_comparison()
    {
        ForecastResult result = Forecaster.Forecast(Series.Linear(2024, 1, 100m, 2m, 18));

        Assert.Equal(Forecaster.AllMethods.Count, result.Accuracy.Count);
        Assert.All(result.Accuracy, item => Assert.False(string.IsNullOrWhiteSpace(item.MethodName)));
    }

    [Fact]
    public void A_method_that_could_not_be_backtested_reports_no_error_rather_than_zero()
    {
        // With six observations the training slices are too short for the linear trend's own
        // six-observation minimum, so it must report null accuracy, not a flattering zero.
        ForecastResult result = Forecaster.Forecast(Series.Linear(2024, 1, 100m, 1m, 6));

        MethodAccuracy linear = result.Accuracy.Single(item => item.Method == ForecastMethod.LinearTrend);

        Assert.Equal(0, linear.EvaluatedOrigins);
        Assert.Null(linear.MeanAbsolutePercentageError);
    }

    [Fact]
    public void An_interval_widens_with_the_horizon()
    {
        // A noisy series produces non-zero residuals, so the bounds must exist and spread.
        ForecastResult result = Forecaster.Forecast(
            Series.Monthly(2024, 1, 100m, 112m, 96m, 118m, 92m, 121m, 99m, 115m, 103m, 120m, 94m, 117m),
            horizon: 3);

        Assert.NotNull(result.ResidualStandardDeviation);
        Assert.True(result.ResidualStandardDeviation > 0d);

        decimal firstSpread = result.Points[0].UpperBound!.Value - result.Points[0].LowerBound!.Value;
        decimal thirdSpread = result.Points[2].UpperBound!.Value - result.Points[2].LowerBound!.Value;

        Assert.True(thirdSpread > firstSpread);
    }

    [Fact]
    public void A_lower_bound_is_never_negative()
    {
        ForecastResult result = Forecaster.Forecast(
            Series.Monthly(2024, 1, 10m, 60m, 5m, 70m, 3m, 80m, 4m, 65m, 8m, 75m),
            horizon: 3);

        Assert.All(result.Points, point => Assert.True(point.LowerBound >= 0m));
    }

    [Fact]
    public void MinimumObservations_is_declared_for_every_method()
    {
        Assert.Equal(3, Forecaster.MinimumObservations(ForecastMethod.SimpleMovingAverage));
        Assert.Equal(3, Forecaster.MinimumObservations(ForecastMethod.WeightedMovingAverage));
        Assert.Equal(4, Forecaster.MinimumObservations(ForecastMethod.ExponentialSmoothing));
        Assert.Equal(6, Forecaster.MinimumObservations(ForecastMethod.LinearTrend));
    }

    [Fact]
    public void Forecast_is_deterministic()
    {
        PricePoint[] points = Series.Monthly(
            2024, 1, 100m, 105m, 103m, 108m, 112m, 110m, 115m, 118m, 116m, 121m, 125m, 123m);

        ForecastResult first = Forecaster.Forecast(points, 3);
        ForecastResult second = Forecaster.Forecast(points, 3);

        Assert.Equal(first.SelectedMethod, second.SelectedMethod);
        Assert.Equal(
            first.Points.Select(point => point.Projected),
            second.Points.Select(point => point.Projected));
    }
}
