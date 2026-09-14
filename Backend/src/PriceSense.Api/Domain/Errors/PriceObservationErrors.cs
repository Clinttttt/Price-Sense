using PriceSense.Api.Domain.Common;

namespace PriceSense.Api.Domain.Errors;

public static class PriceObservationErrors
{
    public static Error NotFound(long observationId) =>
        Error.NotFound("observation.not_found", $"Observation {observationId} was not found.");

    public static Error Duplicate(string commodity, string municipality, DateOnly period) =>
        Error.Conflict(
            "observation.duplicate",
            $"An observation already exists for {commodity} in {municipality} for {period:MMMM yyyy}.");

    public static readonly Error PriceNotPositive =
        Error.Validation("observation.price_not_positive", "Price must be greater than zero.");

    public static Error PeriodInFuture(DateOnly period) =>
        Error.Validation(
            "observation.period_in_future",
            $"{period:MMMM yyyy} is in the future; an observed price cannot be recorded for it.");

    public static readonly Error InvalidDateRange =
        Error.Validation("observation.invalid_date_range", "The start period must not be after the end period.");
}
