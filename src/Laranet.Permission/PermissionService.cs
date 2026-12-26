using Laranet.Permission.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Caching.Memory;

namespace Laranet.Permission;

/// <summary>
/// Built-in <see cref="IPermissionService"/> built on Identity roles, a permission store,
/// and an invalidatable in-process cache.
/// </summary>
/// <param name="store">The permission persistence boundary.</param>
/// <param name="roleManager">Identity's role manager, used to resolve role names.</param>
/// <param name="cache">The in-memory cache of effective permissions.</param>
/// <param name="epoch">The singleton invalidation epoch.</param>
public sealed class PermissionService(
    IPermissionStore store,
    RoleManager<IdentityRole> roleManager,
    IMemoryCache cache,
    PermissionCache epoch) : IPermissionService
{
    private static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(10);

    /// <inheritdoc />
    public Task<IReadOnlyList<Entities.Permission>> GetAllPermissionsAsync(
        CancellationToken cancellationToken = default) =>
        store.GetAllAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<Entities.Permission> CreatePermissionAsync(
        string name,
        string? description = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        var normalized = name.Trim();

        if (await store.FindByNameAsync(normalized, cancellationToken) is not null)
        {
            throw new InvalidOperationException($"Permission '{normalized}' already exists.");
        }

        var permission = await store.CreateAsync(normalized, description?.Trim(), cancellationToken);
        epoch.Invalidate();

        return permission;
    }

    /// <inheritdoc />
    public async Task DeletePermissionAsync(
        string name,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        var permission = await RequirePermissionAsync(name.Trim(), cancellationToken);
        await store.DeleteAsync(permission, cancellationToken);
        epoch.Invalidate();
    }

    /// <inheritdoc />
    public async Task AssignToRoleAsync(
        string roleName,
        string permissionName,
        CancellationToken cancellationToken = default)
    {
        var role = await RequireRoleAsync(roleName, cancellationToken);
        var permission = await RequirePermissionAsync(permissionName, cancellationToken);

        await store.AssignToRoleAsync(role.Id, permission.Id, cancellationToken);
        epoch.Invalidate();
    }

    /// <inheritdoc />
    public async Task RevokeFromRoleAsync(
        string roleName,
        string permissionName,
        CancellationToken cancellationToken = default)
    {
        var role = await RequireRoleAsync(roleName, cancellationToken);
        var permission = await RequirePermissionAsync(permissionName, cancellationToken);

        await store.RevokeFromRoleAsync(role.Id, permission.Id, cancellationToken);
        epoch.Invalidate();
    }

    /// <inheritdoc />
    public async Task AssignToUserAsync(
        string userId,
        string permissionName,
        CancellationToken cancellationToken = default)
    {
        await RequireUserAsync(userId, cancellationToken);
        var permission = await RequirePermissionAsync(permissionName, cancellationToken);

        await store.SetUserPermissionAsync(userId, permission.Id, isDenied: false, cancellationToken);
        epoch.Invalidate();
    }

    /// <inheritdoc />
    public async Task DenyToUserAsync(
        string userId,
        string permissionName,
        CancellationToken cancellationToken = default)
    {
        await RequireUserAsync(userId, cancellationToken);
        var permission = await RequirePermissionAsync(permissionName, cancellationToken);

        await store.SetUserPermissionAsync(userId, permission.Id, isDenied: true, cancellationToken);
        epoch.Invalidate();
    }

    /// <inheritdoc />
    public async Task RevokeFromUserAsync(
        string userId,
        string permissionName,
        CancellationToken cancellationToken = default)
    {
        var permission = await RequirePermissionAsync(permissionName, cancellationToken);

        await store.RevokeFromUserAsync(userId, permission.Id, cancellationToken);
        epoch.Invalidate();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<string>> GetEffectivePermissionsAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);

        var cacheKey = $"Laranet.Permissions:{epoch.Version}:{userId}";

        if (cache.TryGetValue(cacheKey, out string[]? cached) && cached is not null)
        {
            return cached;
        }

        var denials = new HashSet<string>(
            await store.GetUserDenialsAsync(userId, cancellationToken),
            StringComparer.Ordinal);
        var grants = new HashSet<string>(
            await store.GetUserGrantsAsync(userId, cancellationToken),
            StringComparer.Ordinal);

        foreach (var roleId in await store.GetUserRoleIdsAsync(userId, cancellationToken))
        {
            grants.UnionWith(await store.GetRolePermissionNamesAsync(roleId, cancellationToken));
        }

        grants.ExceptWith(denials);

        var effective = grants.OrderBy(name => name, StringComparer.Ordinal).ToArray();
        cache.Set(cacheKey, effective, CacheDuration);

        return effective;
    }

    /// <inheritdoc />
    public async Task<bool> HasPermissionAsync(
        string userId,
        string permissionName,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(permissionName);

        var effective = await GetEffectivePermissionsAsync(userId, cancellationToken);

        return effective.Contains(permissionName.Trim(), StringComparer.Ordinal);
    }

    private async Task<Entities.Permission> RequirePermissionAsync(
        string name,
        CancellationToken cancellationToken)
    {
        var permission = await store.FindByNameAsync(name, cancellationToken);

        return permission ?? throw new InvalidOperationException(
            $"Permission '{name}' does not exist. Create it with CreatePermissionAsync first.");
    }

    private async Task<IdentityRole> RequireRoleAsync(
        string roleName,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(roleName);

        var role = await roleManager.FindByNameAsync(roleName.Trim());

        return role ?? throw new InvalidOperationException(
            $"Role '{roleName}' does not exist. Create roles through Identity's RoleManager.");
    }

    private async Task RequireUserAsync(string userId, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);

        if (!await store.UserExistsAsync(userId, cancellationToken))
        {
            throw new InvalidOperationException($"User '{userId}' does not exist.");
        }
    }
}
