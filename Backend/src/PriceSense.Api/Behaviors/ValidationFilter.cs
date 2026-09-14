using FluentValidation;

namespace PriceSense.Api.Behaviors;

/// <summary>
/// Validates a bound request before the handler runs. Applied per endpoint rather than per group,
/// because a group-wide filter would try to validate route-parameter-only endpoints and silently do
/// nothing.
/// </summary>
internal sealed class ValidationFilter<TRequest>(IEnumerable<IValidator<TRequest>> validators)
    : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next)
    {
        // IEnumerable, not a nullable IValidator: Microsoft DI throws on an unregistered
        // constructor dependency but hands over an empty sequence for a collection. A nullable
        // parameter does not save you here.
        IValidator<TRequest>? validator = validators.FirstOrDefault();

        if (validator is null)
        {
            return await next(context);
        }

        TRequest? request = context.Arguments.OfType<TRequest>().FirstOrDefault();

        if (request is null)
        {
            return await next(context);
        }

        FluentValidation.Results.ValidationResult result =
            await validator.ValidateAsync(request, context.HttpContext.RequestAborted);

        if (result.IsValid)
        {
            return await next(context);
        }

        Dictionary<string, string[]> errors = result.Errors
            .GroupBy(failure => failure.PropertyName)
            .ToDictionary(
                group => group.Key,
                group => group.Select(failure => failure.ErrorMessage).ToArray());

        return Results.ValidationProblem(errors);
    }
}
