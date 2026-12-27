using {{RootNamespace}}.Common;
using {{RootNamespace}}.Config;
using {{RootNamespace}}.Services.Interfaces;
using Laranet.Data.Pagination;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace {{RootNamespace}}.App.Http.Controllers;

/// <summary>
/// Web user directory. Reads the same <see cref="IUserService"/> as the API,
/// authenticated with the Identity web cookie.
/// </summary>
[Authorize(AuthenticationSchemes = AuthenticationConfig.WebScheme)]
public sealed class UsersController(IUserService users) : Controller
{
    /// <summary>Lists users with search, sorting, and pagination.</summary>
    [HttpGet("/users")]
    public async Task<IActionResult> Index(
        [FromQuery] PagedQuery query,
        CancellationToken cancellationToken)
    {
        var result = await users.ListAsync(query, cancellationToken);

        return View(result);
    }
}
