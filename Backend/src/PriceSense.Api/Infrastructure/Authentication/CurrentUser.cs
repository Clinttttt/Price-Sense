using System.Security.Claims;

namespace PriceSense.Api.Infrastructure.Authentication;

/// <summary>
/// The single place that reads claims from <c>HttpContext</c>. Handlers take this rather than
/// <c>ClaimsPrincipal</c>, which keeps commands and queries transport-agnostic.
/// </summary>
public sealed class CurrentUser(IHttpContextAccessor accessor)
{
    private ClaimsPrincipal? Principal => accessor.HttpContext?.User;

    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated ?? false;

    public Guid? Id =>
        Guid.TryParse(Principal?.FindFirstValue(ClaimTypes.NameIdentifier), out Guid id) ? id : null;

    public string? Email => Principal?.FindFirstValue(ClaimTypes.Email);

    public string? DisplayName => Principal?.FindFirstValue(ClaimTypes.Name);

    /// <summary>
    /// Identity recorded on an import. Falls back to a literal rather than an empty string so a
    /// provenance record is never blank.
    /// </summary>
    public string AuditName => Email ?? DisplayName ?? "unknown";
}

/// <summary>
/// Authorization policy names. In <c>Infrastructure</c> because slices reference them, and a slice
/// must never reach into <c>DependencyInjection</c> for a constant.
/// </summary>
public static class Policies
{
    /// <summary>Required for every write: reference data, observations, and imports.</summary>
    public const string ManageData = "data:manage";
}
