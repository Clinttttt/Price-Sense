using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using PriceSense.Api.Domain;
using PriceSense.Api.Infrastructure.Authentication;

namespace PriceSense.Api.DependencyInjection;

public static class AuthenticationServices
{
    public static IServiceCollection AddApiAuthentication(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        JwtOptions options = configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>()
            ?? throw new InvalidOperationException($"The '{JwtOptions.SectionName}' configuration section is missing.");

        if (string.IsNullOrWhiteSpace(options.SigningKey))
        {
            throw new InvalidOperationException(
                "Jwt:SigningKey is not configured. Supply it from configuration or a secret store. " +
                "There is deliberately no default: a known signing key lets anyone mint a valid token.");
        }

        if (Encoding.UTF8.GetByteCount(options.SigningKey) < 32)
        {
            throw new InvalidOperationException(
                "Jwt:SigningKey must be at least 32 bytes for HMAC-SHA256.");
        }

        services.AddSingleton(options);
        services.AddSingleton<JwtTokenService>();

        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(bearer =>
            {
                bearer.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = options.Issuer,
                    ValidateAudience = true,
                    ValidAudience = options.Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(options.SigningKey)),
                    ValidateLifetime = true,
                    // No leeway by default: a five-minute grace period on an expired token is a
                    // surprising default, not a feature.
                    ClockSkew = TimeSpan.Zero,
                    NameClaimType = "name",
                    RoleClaimType = ClaimTypes.Role
                };

                // Map the compact JWT claim names onto the ClaimTypes URIs that CurrentUser reads.
                bearer.MapInboundClaims = true;
            });

        services
            .AddAuthorizationBuilder()
            .AddPolicy(Policies.ManageData, policy => policy
                .RequireAuthenticatedUser()
                .RequireRole(nameof(UserRole.Administrator)));

        return services;
    }

    public static IServiceCollection AddApiCors(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        string[] origins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];

        services.AddCors(cors => cors.AddDefaultPolicy(policy =>
        {
            if (environment.IsDevelopment())
            {
                // Any loopback origin, whatever port the dev server ended up on.
                //
                // The alternative — a hardcoded list of dev ports — drifts the moment someone
                // changes the Angular port because another project already holds the default, and
                // the failure it produces is an opaque browser CORS error rather than anything
                // that points at the config. Scoped to loopback and to Development only, so a
                // deployed environment still uses the explicit list below.
                policy
                    .SetIsOriginAllowed(IsLoopback)
                    .AllowAnyHeader()
                    .AllowAnyMethod();

                return;
            }

            if (origins.Length == 0)
            {
                // No origins configured means no cross-origin access, rather than a permissive
                // wildcard that would quietly expose the API to any site.
                return;
            }

            policy
                .WithOrigins(origins)
                .AllowAnyHeader()
                .AllowAnyMethod();
        }));

        return services;
    }

    private static bool IsLoopback(string origin) =>
        Uri.TryCreate(origin, UriKind.Absolute, out Uri? uri) &&
        uri.Scheme is "http" or "https" &&
        (uri.IsLoopback || uri.Host is "localhost" or "127.0.0.1" or "[::1]");
}
