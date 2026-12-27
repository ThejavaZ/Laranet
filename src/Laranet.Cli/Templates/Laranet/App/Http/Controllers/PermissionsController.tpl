using Laranet.Permission;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace {{RootNamespace}}.App.Http.Controllers;

/// <summary>
/// Read-only permission catalog. It becomes populated when the optional
/// <c>install:permission</c> integration is installed and registered.
/// </summary>
[Authorize(AuthenticationSchemes = "Identity.Application")]
public sealed class PermissionsController(IServiceProvider services) : Controller
{
    /// <summary>Shows the permission catalog without mutation controls.</summary>
    [HttpGet("/permissions")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var inspection = services.GetService<IPermissionInspectionService>();
        var snapshot = inspection is null
            ? null
            : await inspection.GetSnapshotAsync(cancellationToken);

        return View("~/Views/Security/Permissions.cshtml", snapshot);
    }
}
