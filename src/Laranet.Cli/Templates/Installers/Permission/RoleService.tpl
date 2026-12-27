using {{Namespace}}.Services.Interfaces;
using Laranet.Permission;
using Microsoft.AspNetCore.Identity;

namespace {{Namespace}}.Services;

/// <summary>
/// Role use cases over Identity. Assignments go through
/// <see cref="IPermissionService"/> because it invalidates the effective-permission
/// cache; writing the join table directly would leave stale authorizations behind.
/// </summary>
public sealed class RoleService(
    RoleManager<IdentityRole> roles,
    IPermissionService permissions,
    IPermissionStore store) : IRoleService
{
    /// <inheritdoc />
    public Task<IReadOnlyList<IdentityRole>> ListAsync(
        CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<IdentityRole>>(
            roles.Roles.OrderBy(role => role.Name).ToArray());

    /// <inheritdoc />
    public Task<IdentityRole?> GetByIdAsync(
        string id,
        CancellationToken cancellationToken = default) =>
        roles.FindByIdAsync(id);

    /// <inheritdoc />
    public async Task<IdentityRole> CreateAsync(
        string name,
        CancellationToken cancellationToken = default)
    {
        var role = new IdentityRole(name.Trim());
        var result = await roles.CreateAsync(role);

        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                string.Join("; ", result.Errors.Select(error => error.Description)));
        }

        return role;
    }

    /// <inheritdoc />
    public async Task<IdentityRole?> UpdateAsync(
        string id,
        string name,
        CancellationToken cancellationToken = default)
    {
        var role = await roles.FindByIdAsync(id);

        if (role is null)
        {
            return null;
        }

        role.Name = name.Trim();
        var result = await roles.UpdateAsync(role);

        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                string.Join("; ", result.Errors.Select(error => error.Description)));
        }

        return role;
    }

    /// <inheritdoc />
    public async Task<bool> DeleteAsync(string id, CancellationToken cancellationToken = default)
    {
        var role = await roles.FindByIdAsync(id);

        return role is not null && (await roles.DeleteAsync(role)).Succeeded;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<string>> GetPermissionNamesAsync(
        string roleId,
        CancellationToken cancellationToken = default)
    {
        var role = await roles.FindByIdAsync(roleId);

        return role is null
            ? []
            : await store.GetRolePermissionNamesAsync(role.Id, cancellationToken);
    }

    /// <inheritdoc />
    public async Task AssignPermissionAsync(
        string roleId,
        string permissionName,
        CancellationToken cancellationToken = default)
    {
        var role = await RequireRoleAsync(roleId);

        await permissions.AssignToRoleAsync(role.Name!, permissionName, cancellationToken);
    }

    /// <inheritdoc />
    public async Task RevokePermissionAsync(
        string roleId,
        string permissionName,
        CancellationToken cancellationToken = default)
    {
        var role = await RequireRoleAsync(roleId);

        await permissions.RevokeFromRoleAsync(role.Name!, permissionName, cancellationToken);
    }

    private async Task<IdentityRole> RequireRoleAsync(string roleId)
    {
        var role = await roles.FindByIdAsync(roleId);

        if (role is null)
        {
            throw new KeyNotFoundException($"Role '{roleId}' was not found.");
        }

        return role;
    }
}
