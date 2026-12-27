using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace {{RootNamespace}}.App.Http.Controllers;

/// <summary>
/// Read-only Identity roles catalog. Run <c>laranet install:permission --endpoints</c>
/// to replace this with an editable CRUD screen.
/// </summary>
[Authorize(AuthenticationSchemes = "Identity.Application")]
public sealed class RolesController(RoleManager<IdentityRole> roles) : Controller
{
    /// <summary>Lists Identity roles.</summary>
    [HttpGet("/roles")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var items = await roles.Roles.AsNoTracking()
            .OrderBy(role => role.Name)
            .ToArrayAsync(cancellationToken);

        return View(items);
    }
}
