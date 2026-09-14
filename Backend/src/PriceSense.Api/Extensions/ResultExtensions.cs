using PriceSense.Api.Domain.Common;

namespace PriceSense.Api.Extensions;

/// <summary>
/// The only place an error category becomes an HTTP status. Keeping the mapping here is what lets
/// <c>Result</c> and <c>Error</c> stay free of ASP.NET Core types.
/// </summary>
public static class ResultExtensions
{
    public static IResult ToHttpResult<TValue>(this Result<TValue> result, int successStatusCode = StatusCodes.Status200OK) =>
        result.IsSuccess
            ? Success(result.Value, successStatusCode)
            : Problem(result.Error);

    public static IResult ToHttpResult(this Result result) =>
        result.IsSuccess
            ? Results.NoContent()
            : Problem(result.Error);

    /// <summary>For a created resource, with the location of the new row.</summary>
    public static IResult ToCreatedResult<TValue>(this Result<TValue> result, Func<TValue, string> location) =>
        result.IsSuccess
            ? Results.Created(location(result.Value), result.Value)
            : Problem(result.Error);

    private static IResult Success<TValue>(TValue value, int statusCode) =>
        statusCode == StatusCodes.Status200OK
            ? Results.Ok(value)
            : Results.Json(value, statusCode: statusCode);

    private static IResult Problem(Error error)
    {
        (int status, string title) = error.Type switch
        {
            ErrorType.Validation => (StatusCodes.Status400BadRequest, "Validation failed"),
            ErrorType.Unauthorized => (StatusCodes.Status401Unauthorized, "Authentication required"),
            ErrorType.Forbidden => (StatusCodes.Status403Forbidden, "Access denied"),
            ErrorType.NotFound => (StatusCodes.Status404NotFound, "Resource not found"),
            ErrorType.Conflict => (StatusCodes.Status409Conflict, "Conflict"),
            _ => (StatusCodes.Status400BadRequest, "Request failed")
        };

        return Results.Problem(
            title: title,
            detail: error.Description,
            statusCode: status,
            // The stable error code travels as an extension so a client can branch on it without
            // parsing prose.
            extensions: new Dictionary<string, object?> { ["code"] = error.Code });
    }
}
