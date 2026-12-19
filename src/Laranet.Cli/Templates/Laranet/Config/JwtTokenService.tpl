using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace {{RootNamespace}}.Config;

/// <summary>
/// Issues the access tokens returned by the auth endpoints.
/// </summary>
/// <remarks>
/// Only creates tokens; validating them is the middleware's job. The signing key and
/// the claims come from the <c>Auth</c> section, so rotating the secret invalidates
/// every outstanding token.
/// </remarks>
public sealed class JwtTokenService(IConfiguration configuration, TimeProvider clock)
{
    /// <summary>
    /// Creates a signed access token for the given subject.
    /// </summary>
    public (string Token, DateTimeOffset ExpiresAt) Create(
        string subject,
        IEnumerable<Claim>? claims = null)
    {
        var secret = configuration["Auth:Secret"]
            ?? throw new InvalidOperationException("Auth:Secret is not configured.");
        var issuer = configuration["Auth:Issuer"] ?? "{{RootNamespace}}";
        var audience = configuration["Auth:Audience"] ?? "{{RootNamespace}}.Client";
        var lifetime = AuthenticationConfig.GetAccessTokenLifetime(configuration);
        var now = clock.GetUtcNow();
        var expires = now + lifetime;

        var identity = new ClaimsIdentity(
            [new Claim(JwtRegisteredClaimNames.Sub, subject), .. claims ?? []],
            authenticationType: "jwt");

        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: identity.Claims,
            notBefore: now.UtcDateTime,
            expires: expires.UtcDateTime,
            signingCredentials: new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret)),
                SecurityAlgorithms.HmacSha256));

        return (new JwtSecurityTokenHandler().WriteToken(token), expires);
    }
}
