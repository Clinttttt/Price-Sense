using PriceSense.Api.Domain.Common;

namespace PriceSense.Api.Domain.Errors;

public static class AnalyticsErrors
{
    /// <summary>
    /// No observation matched the filter at all. Distinct from insufficient data, which means rows
    /// exist but too few to compute the requested statistic — the UI says different things for each.
    /// </summary>
    public static Error NoObservations(string commodity, string municipality) =>
        Error.NotFound(
            "analytics.no_observations",
            $"No price observations are recorded for {commodity} in {municipality}.");

    public static Error InsufficientData(string analytic, int available, int required) =>
        Error.Validation(
            "analytics.insufficient_data",
            $"{analytic} needs at least {required} monthly observations; {available} are available.");

    public static readonly Error InvalidHorizon =
        Error.Validation("analytics.invalid_horizon", "The forecast horizon must be between 1 and 3 months.");
}
