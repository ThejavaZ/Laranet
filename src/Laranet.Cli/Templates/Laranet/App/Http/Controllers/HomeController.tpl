using Microsoft.AspNetCore.Mvc;

namespace {{RootNamespace}}.App.Http.Controllers;

/// <summary>
/// Serves the Laranet welcome page from the conventional route in <c>Routes/Web.cs</c>.
/// </summary>
public sealed class HomeController : Controller
{
    /// <summary>Shows the application welcome page at the root URL.</summary>
    public IActionResult Welcome()
    {
        return View();
    }

    /// <summary>Shows the branded error page.</summary>
    public IActionResult Error(int? id)
    {
        ViewData["StatusCode"] = id ?? StatusCodes.Status500InternalServerError;

        return View();
    }
}
