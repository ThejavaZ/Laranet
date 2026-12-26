using Laranet.Permission.Entities;

namespace Laranet.Permission;

/// <summary>
/// Manages the permission catalog and effective permissions for Identity users and roles.
/// </summary>
public interface IPermissionService
{
    /// <summary>Gets the full permission catalog.</summary>
    Task<IReadOnlyList<Entities.Permission>> GetAllPermissionsAsync(
        CancellationToken cancellationToken = default);

    /// <summary>Creates a named permission.</summary>
    Task<Entities.Permission> CreatePermissionAsync(
        string name,
        string? description = null,
        CancellationToken cancellationToken = default);

    /// <summary>Deletes a permission and all of its assignments.</summary>
    Task DeletePermissionAsync(string name, CancellationToken cancellationToken = default);

    /// <summary>Assigns a permission to an Identity role by role name.</summary>
    Task AssignToRoleAsync(
        string roleName,
        string permissionName,
        CancellationToken cancellationToken = default);

    /// <summary>Revokes a permission from an Identity role by role name.</summary>
    Task RevokeFromRoleAsync(
        string roleName,
        string permissionName,
        CancellationToken cancellationToken = default);

    /// <summary>Grants a permission directly to a user.</summary>
    Task AssignToUserAsync(
        string userId,
        string permissionName,
        CancellationToken cancellationToken = default);

    /// <summary>Explicitly denies a permission to a user, overriding role grants.</summary>
    Task DenyToUserAsync(
        string userId,
        string permissionName,
        CancellationToken cancellationToken = default);

    /// <summary>Removes a direct grant or denial from a user.</summary>
    Task RevokeFromUserAsync(
        string userId,
        string permissionName,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the effective permission names for a user after applying precedence:
    /// direct denials &gt; direct grants &gt; role grants &gt; deny by default.
    /// </summary>
    Task<IReadOnlyList<string>> GetEffectivePermissionsAsync(
        string userId,
        CancellationToken cancellationToken = default);

    /// <summary>Checks whether a user has a specific effective permission.</summary>
    Task<bool> HasPermissionAsync(
        string userId,
        string permissionName,
        CancellationToken cancellationToken = default);
}
