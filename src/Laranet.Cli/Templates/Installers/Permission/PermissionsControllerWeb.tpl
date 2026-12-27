using System.ComponentModel.DataAnnotations;
using {{Namespace}}.Services.Interfaces;
using Laranet.Permission.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace {{Namespace}}.App.Http.Controllers;

/// <summary>
/// Web CRUD for the permission catalog, authenticated with the Identity cookie.
/// API clients use <see cref="PermissionController"/> instead.
/// </summary>
[Authorize(AuthenticationSchemes = "Identity.Application")]
public sealed class PermissionsController(IPermissionCatalogService catalog) : Controller
{
    /// <summary>Lists permissions, optionally filtered by name or description.</summary>
    [HttpGet("/permissions")]
    public async Task<IActionResult> Index(string? search, CancellationToken cancellationToken)
    {
        var term = search?.Trim();
        var items = await catalog.ListAsync(cancellationToken);

        if (!string.IsNullOrEmpty(term))
        {
            items = items
                .Where(permission =>
                    permission.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    (permission.Description ?? string.Empty)
                        .Contains(term, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        return View(new PermissionsModel
        {
            Items = items,
            Search = term ?? string.Empty,
        });
    }

    /// <summary>Shows the edit form for one permission.</summary>
    [HttpGet("/permissions/{id}/edit")]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var permission = await catalog.GetByIdAsync(id, cancellationToken);

        if (permission is null)
        {
            return NotFound();
        }

        ViewData["PermissionId"] = id;

        return View(new PermissionForm
        {
            Name = permission.Name,
            Description = permission.Description,
        });
    }

    /// <summary>Creates a permission from the form.</summary>
    [HttpPost("/permissions")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(PermissionForm form, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = FirstModelError();

            return RedirectToAction(nameof(Index));
        }

        try
        {
            await catalog.CreateAsync(form.Name, form.Description, cancellationToken);
            TempData["Status"] = $"Permission '{form.Name.Trim()}' created.";
        }
        catch (InvalidOperationException exception)
        {
            TempData["Error"] = exception.Message;
        }

        return RedirectToAction(nameof(Index));
    }

    /// <summary>Updates a permission from the edit form.</summary>
    [HttpPost("/permissions/{id}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(
        int id,
        PermissionForm form,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            ViewData["PermissionId"] = id;

            return View("Edit", form);
        }

        var updated = await catalog.UpdateAsync(id, form.Name, form.Description, cancellationToken);

        if (updated is null)
        {
            TempData["Error"] = "The permission no longer exists.";
        }
        else
        {
            TempData["Status"] = $"Permission '{updated.Name}' updated.";
        }

        return RedirectToAction(nameof(Index));
    }

    /// <summary>Deletes a permission and its assignments.</summary>
    [HttpPost("/permissions/{id}/delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        if (await catalog.DeleteAsync(id, cancellationToken))
        {
            TempData["Status"] = "Permission deleted.";
        }
        else
        {
            TempData["Error"] = "The permission no longer exists.";
        }

        return RedirectToAction(nameof(Index));
    }

    private string FirstModelError() =>
        ModelState.Values
            .SelectMany(value => value.Errors)
            .Select(error => error.ErrorMessage)
            .FirstOrDefault() ?? "The form is invalid.";

    /// <summary>Permission form bound from the browser.</summary>
    public sealed record PermissionForm
    {
        [Required]
        [MaxLength(200)]
        public string Name { get; init; } = string.Empty;

        [MaxLength(500)]
        public string? Description { get; init; }
    }

    /// <summary>List model for the permissions screen.</summary>
    public sealed record PermissionsModel
    {
        public required IReadOnlyList<Permission> Items { get; init; }

        public string Search { get; init; } = string.Empty;
    }
}
