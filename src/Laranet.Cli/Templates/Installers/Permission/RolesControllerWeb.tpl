using System.ComponentModel.DataAnnotations;
using {{Namespace}}.Services.Interfaces;
using Laranet.Permission.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace {{Namespace}}.App.Http.Controllers;

/// <summary>
/// Web CRUD for Identity roles and their permission assignments, authenticated with
/// the Identity cookie. API clients use <see cref="RoleController"/> instead.
/// </summary>
[Authorize(AuthenticationSchemes = "Identity.Application")]
public sealed class RolesController(
    IRoleService roles,
    IPermissionCatalogService catalog) : Controller
{
    /// <summary>Lists roles, optionally filtered by name.</summary>
    [HttpGet("/roles")]
    public async Task<IActionResult> Index(string? search, CancellationToken cancellationToken)
    {
        var term = search?.Trim();
        var items = await roles.ListAsync(cancellationToken);

        if (!string.IsNullOrEmpty(term))
        {
            items = items
                .Where(role => (role.Name ?? string.Empty)
                    .Contains(term, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        return View(new RolesModel
        {
            Items = items,
            Search = term ?? string.Empty,
        });
    }

    /// <summary>Shows one role and its permission assignments.</summary>
    [HttpGet("/roles/{id}")]
    public async Task<IActionResult> Show(string id, CancellationToken cancellationToken)
    {
        var role = await roles.GetByIdAsync(id, cancellationToken);

        if (role is null)
        {
            return NotFound();
        }

        return View("Permissions", new RolePermissionsModel
        {
            Role = role,
            Assigned = await roles.GetPermissionNamesAsync(id, cancellationToken),
            All = await catalog.ListAsync(cancellationToken),
        });
    }

    /// <summary>Creates a role from the form.</summary>
    [HttpPost("/roles")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(RoleForm form, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = FirstModelError();

            return RedirectToAction(nameof(Index));
        }

        try
        {
            await roles.CreateAsync(form.Name, cancellationToken);
            TempData["Status"] = $"Role '{form.Name.Trim()}' created.";
        }
        catch (InvalidOperationException exception)
        {
            TempData["Error"] = exception.Message;
        }

        return RedirectToAction(nameof(Index));
    }

    /// <summary>Shows the rename form for one role.</summary>
    [HttpGet("/roles/{id}/edit")]
    public async Task<IActionResult> Edit(string id, CancellationToken cancellationToken)
    {
        var role = await roles.GetByIdAsync(id, cancellationToken);

        if (role is null)
        {
            return NotFound();
        }

        ViewData["RoleId"] = id;

        return View(new RoleForm { Name = role.Name ?? string.Empty });
    }

    /// <summary>Renames a role.</summary>
    [HttpPost("/roles/{id}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(
        string id,
        RoleForm form,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            ViewData["RoleId"] = id;

            return View("Edit", form);
        }

        var updated = await roles.UpdateAsync(id, form.Name, cancellationToken);

        if (updated is null)
        {
            TempData["Error"] = "The role no longer exists.";

            return RedirectToAction(nameof(Index));
        }

        TempData["Status"] = $"Role '{updated.Name}' updated.";

        return RedirectToAction(nameof(Index));
    }

    /// <summary>Replaces the permissions granted to a role with the posted selection.</summary>
    [HttpPost("/roles/{id}/permissions")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdatePermissions(
        string id,
        List<string>? selected,
        CancellationToken cancellationToken)
    {
        var role = await roles.GetByIdAsync(id, cancellationToken);

        if (role is null)
        {
            return NotFound();
        }

        var current = await roles.GetPermissionNamesAsync(id, cancellationToken);
        var requested = selected ?? [];

        foreach (var permission in current.Except(requested, StringComparer.Ordinal))
        {
            await roles.RevokePermissionAsync(id, permission, cancellationToken);
        }

        foreach (var permission in requested.Except(current, StringComparer.Ordinal))
        {
            await roles.AssignPermissionAsync(id, permission, cancellationToken);
        }

        TempData["Status"] = "Permissions updated.";

        return RedirectToAction(nameof(Show), new { id });
    }

    /// <summary>Deletes a role.</summary>
    [HttpPost("/roles/{id}/delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string id, CancellationToken cancellationToken)
    {
        if (await roles.DeleteAsync(id, cancellationToken))
        {
            TempData["Status"] = "Role deleted.";
        }
        else
        {
            TempData["Error"] = "The role no longer exists.";
        }

        return RedirectToAction(nameof(Index));
    }

    private string FirstModelError() =>
        ModelState.Values
            .SelectMany(value => value.Errors)
            .Select(error => error.ErrorMessage)
            .FirstOrDefault() ?? "The form is invalid.";

    /// <summary>Role form bound from the browser.</summary>
    public sealed record RoleForm
    {
        [Required]
        [MaxLength(100)]
        public string Name { get; init; } = string.Empty;
    }

    /// <summary>List model for the roles screen.</summary>
    public sealed record RolesModel
    {
        public required IReadOnlyList<IdentityRole> Items { get; init; }

        public string Search { get; init; } = string.Empty;
    }

    /// <summary>Role plus its permission assignments for the management screen.</summary>
    public sealed record RolePermissionsModel
    {
        public required IdentityRole Role { get; init; }

        public IReadOnlyList<string> Assigned { get; init; } = [];

        public IReadOnlyList<Permission> All { get; init; } = [];
    }
}
