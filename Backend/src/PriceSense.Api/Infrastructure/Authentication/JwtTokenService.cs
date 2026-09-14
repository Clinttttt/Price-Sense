using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using PriceSense.Api.Domain;

// Two referenced libraries both declare JwtRegisteredClaimNames. An explicit alias picks one
// deliberately instead of letting using-order decide.
using JwtClaims = Microsoft.IdentityModel.JsonWebTokens.JwtRegisteredClaimNames;

namespace PriceSense.Api.Infrastructure.Authentication;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; init; } = string.Empty;

    public string Audience { get; init; } = string.Empty;

    public string SigningKey { get; init; } = string.Empty;

    public int AccessTokenLifetimeMinutes { get; init; } = 120;
}

/// <summary>
/// Issues access tokens. In <c>Infrastructure</c> rather than beside the login slice because the
/// seeder needs it too.
/// </summary>
public sealed class JwtTokenService(JwtOptions options, TimeProvider timeProvider)
{
    public (string Token, DateTime ExpiresAtUtc) CreateAccessToken(User user)
    {
        DateTime issuedAt = timeProvider.GetUtcNow().UtcDateTime;
        DateTime expiresAt = issuedAt.AddMinutes(options.AccessTokenLifetimeMinutes);

        Claim[] claims =
        [
            new(JwtClaims.Sub, user.Id.ToString()),
            new(JwtClaims.Email, user.Email),
            new(JwtClaims.Name, user.DisplayName),
            new(ClaimTypes.Role, user.Role.ToString()),
            new(JwtClaims.Jti, Guid.CreateVersion7().ToString())
        ];

        var credentials = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(options.SigningKey)),
            SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: options.Issuer,
            audience: options.Audience,
            claims: claims,
            notBefore: issuedAt,
            expires: expiresAt,
            signingCredentials: credentials);

        return (new JwtSecurityTokenHandler().WriteToken(token), expiresAt);
    }
}
