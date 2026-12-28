using {{Namespace}}.App.Http.Requests;
using Laranet.MultiTenancy;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace {{Namespace}}.App.Http.Controllers;

/// <summary>
/// Web CRUD for the tenant catalog, authenticated with the Identity cookie.
/// API clients use <see cref="TenantController"/> instead.
/// </summary>
[Authorize(AuthenticationSchemes = "Identity.Application")]
public sealed class TenantsController(ITenantService tenants) : Controller
{
    /// <summary>Lists tenants, optionally filtered by name or identifier.</summary>
    [HttpGet("/tenants")]
    public async Task<IActionResult> Index(string? search, CancellationToken cancellationToken)
    {
        var term = search?.Trim();
        var items = await tenants.ListAsync(cancellationToken);

        if (!string.IsNullOrEmpty(term))
        {
            items = items
                .Where(tenant =>
                    tenant.Id.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    tenant.Name.Contains(term, StringComparison.OrdinalIgnoreCase))
                .ToArray();
        }

        return View(new TenantsModel
        {
            Items = items,
            Search = term ?? string.Empty,
        });
    }

    /// <summary>Shows the edit form for a tenant.</summary>
    [HttpGet("/tenants/{id}/edit")]
    public async Task<IActionResult> Edit(string id, CancellationToken cancellationToken)
    {
        var tenant = await tenants.GetByIdAsync(id, cancellationToken);

        return tenant is null
            ? NotFound()
            : View(new TenantForm
            {
                Id = tenant.Id,
                Name = tenant.Name,
                Slug = tenant.Slug,
                IsActive = tenant.IsActive,
            });
    }

    /// <summary>Creates a tenant.</summary>
    [HttpPost("/tenants")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        StoreTenantRequest request,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return RedirectToAction(nameof(Index));
        }

        try
        {
            await tenants.CreateAsync(
                request.Id,
                request.Name,
                request.Slug,
                cancellationToken);
            TempData["StatusMessage"] = "Tenant created.";
        }
        catch (InvalidOperationException exception)
        {
            TempData["ErrorMessage"] = exception.Message;
        }

        return RedirectToAction(nameof(Index));
    }

    /// <summary>Updates a tenant.</summary>
    [HttpPost("/tenants/{id}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(
        string id,
        UpdateTenantRequest request,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return RedirectToAction(nameof(Edit), new { id });
        }

        try
        {
            var updated = await tenants.UpdateAsync(
                id,
                request.Name,
                request.Slug,
                request.IsActive,
                cancellationToken);

            if (updated is null)
            {
                return NotFound();
            }

            TempData["StatusMessage"] = "Tenant updated.";
        }
        catch (InvalidOperationException exception)
        {
            TempData["ErrorMessage"] = exception.Message;
        }

        return RedirectToAction(nameof(Index));
    }

    /// <summary>Deletes a tenant.</summary>
    [HttpPost("/tenants/{id}/delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(
        string id,
        CancellationToken cancellationToken)
    {
        if (!await tenants.DeleteAsync(id, cancellationToken))
        {
            return NotFound();
        }

        TempData["StatusMessage"] = "Tenant deleted.";

        return RedirectToAction(nameof(Index));
    }

    /// <summary>View model for the tenant list.</summary>
    public sealed class TenantsModel
    {
        public IReadOnlyList<Laranet.MultiTenancy.Entities.Tenant> Items { get; init; } = [];

        public string Search { get; init; } = string.Empty;
    }

    /// <summary>View model for the tenant edit form.</summary>
    public sealed class TenantForm
    {
        public string Id { get; init; } = string.Empty;

        public string Name { get; init; } = string.Empty;

        public string? Slug { get; init; }

        public bool IsActive { get; init; } = true;
    }
}
