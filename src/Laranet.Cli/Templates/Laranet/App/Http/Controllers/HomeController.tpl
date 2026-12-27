using {{RootNamespace}}.Common;
using {{RootNamespace}}.Services.Interfaces;
using Laranet.Permission;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace {{RootNamespace}}.App.Http.Controllers;

/// <summary>
/// Serves the dashboard at the conventional route in <c>Routes/Web.cs</c>.
/// </summary>
public sealed class HomeController(
    IUserService users,
    RoleManager<IdentityRole> roles,
    IServiceProvider services) : Controller
{
    /// <summary>Shows the dashboard at the root URL.</summary>
    public async Task<IActionResult> Welcome(CancellationToken cancellationToken)
    {
        return View(await LoadDashboardAsync(cancellationToken));
    }

    /// <summary>Shows the branded error page.</summary>
    public IActionResult Error(int? id)
    {
        ViewData["StatusCode"] = id ?? StatusCodes.Status500InternalServerError;

        return View();
    }

    /// <summary>
    /// Counts users, roles, and permissions. Every count is optional: the home page
    /// must still render on a fresh project where the database does not exist yet or
    /// where the permission integration has not been installed.
    /// </summary>
    private async Task<DashboardModel> LoadDashboardAsync(CancellationToken cancellationToken)
    {
        try
        {
            var userCount = (await users.ListAsync(
                new PagedQuery { Page = 1, PageSize = 1 },
                cancellationToken)).TotalCount;
            var roleCount = await roles.Roles.CountAsync(cancellationToken);
            var permissionService = services.GetService<IPermissionService>();
            var permissionCount = permissionService is null
                ? null
                : (int?)(await permissionService.GetAllPermissionsAsync(cancellationToken)).Count;

            return new DashboardModel(userCount, roleCount, permissionCount);
        }
        catch (Exception)
        {
            return new DashboardModel(null, null, null);
        }
    }

    /// <summary>Dashboard totals; <see langword="null"/> means "not available yet".</summary>
    public sealed record DashboardModel(int? Users, int? Roles, int? Permissions);
}
