using {{Namespace}}.App.Http.Contracts;
using {{Namespace}}.App.Http.Requests;
using {{Namespace}}.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace {{Namespace}}.App.Http.Controllers;

/// <summary>
/// Permission catalog CRUD. The catalog service owns cache invalidation, so every
/// mutation keeps effective-permission caches consistent.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class PermissionController(IPermissionCatalogService permissions) : ControllerBase
{
    /// <summary>Lists the permission catalog.</summary>
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken) =>
        Ok((await permissions.ListAsync(cancellationToken))
            .Select(PermissionResource.FromEntity)
            .ToArray());

    /// <summary>Returns one permission by identifier.</summary>
    [HttpGet("{id:int}")]
    public async Task<IActionResult> Show(int id, CancellationToken cancellationToken)
    {
        var permission = await permissions.GetByIdAsync(id, cancellationToken);

        return permission is null ? NotFound() : Ok(PermissionResource.FromEntity(permission));
    }

    /// <summary>Creates a permission.</summary>
    [HttpPost]
    public async Task<IActionResult> Store(
        [FromBody] StorePermissionRequest request,
        CancellationToken cancellationToken)
    {
        var created = await permissions.CreateAsync(
            request.Name,
            request.Description,
            cancellationToken);

        return CreatedAtAction(
            nameof(Show),
            new { id = created.Id },
            PermissionResource.FromEntity(created));
    }

    /// <summary>Updates a permission name or description.</summary>
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(
        int id,
        [FromBody] UpdatePermissionRequest request,
        CancellationToken cancellationToken)
    {
        var updated = await permissions.UpdateAsync(
            id,
            request.Name,
            request.Description,
            cancellationToken);

        return updated is null ? NotFound() : Ok(PermissionResource.FromEntity(updated));
    }

    /// <summary>Deletes a permission and its assignments.</summary>
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Destroy(int id, CancellationToken cancellationToken) =>
        await permissions.DeleteAsync(id, cancellationToken) ? NoContent() : NotFound();
}
