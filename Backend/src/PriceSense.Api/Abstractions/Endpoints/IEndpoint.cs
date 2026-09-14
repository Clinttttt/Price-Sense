namespace PriceSense.Api.Abstractions.Endpoints;

/// <summary>
/// Implemented once per slice. Discovered by an assembly scan at startup, so adding a slice
/// never requires editing a shared registration file.
/// </summary>
public interface IEndpoint
{
    void MapEndpoint(IEndpointRouteBuilder app);
}
