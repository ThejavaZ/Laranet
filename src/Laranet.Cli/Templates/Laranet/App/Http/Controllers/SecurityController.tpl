using {{RootNamespace}}.DbContexts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace {{RootNamespace}}.App.Http.Controllers;

/// <summary>
/// Read-only Identity catalogs. Credentials, external login links, and tokens are
/// never edited from this UI.
/// </summary>
[Authorize(AuthenticationSchemes = "Identity.Application")]
public sealed class SecurityController(
    AppDbContext db,
    RoleManager<IdentityRole> roles) : Controller
{
    /// <summary>Lists Identity roles.</summary>
    [HttpGet("/roles")]
    public async Task<IActionResult> Roles(CancellationToken cancellationToken) =>
        View("~/Views/Security/Roles.cshtml", await roles.Roles.AsNoTracking()
            .OrderBy(role => role.Name)
            .ToArrayAsync(cancellationToken));

    /// <summary>Lists external login registrations without mutation controls.</summary>
    [HttpGet("/security/logins")]
    public async Task<IActionResult> Logins(CancellationToken cancellationToken) =>
        View("~/Views/Security/Logins.cshtml", (await db.Set<IdentityUserLogin<string>>()
            .AsNoTracking()
            .OrderBy(login => login.LoginProvider)
            .Take(200)
            .ToArrayAsync(cancellationToken))
            .Select(login => new LoginRow(
                login.UserId,
                login.LoginProvider,
                login.ProviderDisplayName,
                login.ProviderKey.Length > 8
                    ? login.ProviderKey[..4] + "…" + login.ProviderKey[^4..]
                    : "***"))
            .ToArray());

    /// <summary>Lists authentication token metadata with values permanently masked.</summary>
    [HttpGet("/security/tokens")]
    public async Task<IActionResult> Tokens(CancellationToken cancellationToken) =>
        View("~/Views/Security/Tokens.cshtml", await db.Set<IdentityUserToken<string>>()
            .AsNoTracking()
            .OrderBy(token => token.LoginProvider)
            .Select(token => new TokenRow(
                token.UserId,
                token.LoginProvider,
                token.Name,
                "***"))
            .Take(200)
            .ToArrayAsync(cancellationToken));

    /// <summary>Read-only external login row.</summary>
    public sealed record LoginRow(
        string UserId,
        string LoginProvider,
        string? ProviderDisplayName,
        string ProviderKey);

    /// <summary>Read-only authentication token row.</summary>
    public sealed record TokenRow(
        string UserId,
        string LoginProvider,
        string Name,
        string Value);
}
