using {{Namespace}}.App.Http.Contracts;
using {{Namespace}}.App.Http.Requests;
using {{Namespace}}.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace {{Namespace}}.App.Http.Controllers;

/// <summary>
/// Role CRUD and role-to-permission assignments. Rules live in
/// <see cref="IRoleService"/>; this class only translates HTTP into service calls.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class RoleController(IRoleService roles) : ControllerBase
{
    /// <summary>Lists every Identity role.</summary>
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken) =>
        Ok((await roles.ListAsync(cancellationToken))
            .Select(RoleResource.FromEntity)
            .ToArray());

    /// <summary>Returns one role by identifier.</summary>
    [HttpGet("{id}")]
    public async Task<IActionResult> Show(string id, CancellationToken cancellationToken)
    {
        var role = await roles.GetByIdAsync(id, cancellationToken);

        return role is null ? NotFound() : Ok(RoleResource.FromEntity(role));
    }

    /// <summary>Creates a role.</summary>
    [HttpPost]
    public async Task<IActionResult> Store(
        [FromBody] StoreRoleRequest request,
        CancellationToken cancellationToken)
    {
        var role = await roles.CreateAsync(request.Name, cancellationToken);

        return CreatedAtAction(
            nameof(Show),
            new { id = role.Id },
            RoleResource.FromEntity(role));
    }

    /// <summary>Renames a role.</summary>
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(
        string id,
        [FromBody] UpdateRoleRequest request,
        CancellationToken cancellationToken)
    {
        var role = await roles.UpdateAsync(id, request.Name, cancellationToken);

        return role is null ? NotFound() : Ok(RoleResource.FromEntity(role));
    }

    /// <summary>Deletes a role.</summary>
    [HttpDelete("{id}")]
    public async Task<IActionResult> Destroy(string id, CancellationToken cancellationToken) =>
        await roles.DeleteAsync(id, cancellationToken) ? NoContent() : NotFound();

    /// <summary>Lists the permission names granted to a role.</summary>
    [HttpGet("{id}/permissions")]
    public async Task<IActionResult> GetPermissions(
        string id,
        CancellationToken cancellationToken) =>
        Ok(await roles.GetPermissionNamesAsync(id, cancellationToken));

    /// <summary>Grants one permission to a role.</summary>
    [HttpPost("{id}/permissions/{permissionName}")]
    public async Task<IActionResult> Assign(
        string id,
        string permissionName,
        CancellationToken cancellationToken)
    {
        await roles.AssignPermissionAsync(id, permissionName, cancellationToken);

        return NoContent();
    }

    /// <summary>Revokes one permission from a role.</summary>
    [HttpDelete("{id}/permissions/{permissionName}")]
    public async Task<IActionResult> Revoke(
        string id,
        string permissionName,
        CancellationToken cancellationToken)
    {
        await roles.RevokePermissionAsync(id, permissionName, cancellationToken);

        return NoContent();
    }
}
