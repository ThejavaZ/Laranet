using Laranet.Permission.Entities;

namespace Laranet.Permission;

/// <summary>
/// Persistence boundary for permission assignments. Implemented by
/// <see cref="EfCorePermissionStore{TContext}"/>.
/// </summary>
public interface IPermissionStore
{
    /// <summary>Finds a permission by its unique name.</summary>
    Task<Entities.Permission?> FindByNameAsync(string name, CancellationToken cancellationToken = default);

    /// <summary>Gets the full permission catalog.</summary>
    Task<IReadOnlyList<Entities.Permission>> GetAllAsync(CancellationToken cancellationToken = default);

    /// <summary>Creates a new permission.</summary>
    Task<Entities.Permission> CreateAsync(string name, string? description, CancellationToken cancellationToken = default);

    /// <summary>Deletes a permission and its role/user assignments.</summary>
    Task DeleteAsync(Entities.Permission permission, CancellationToken cancellationToken = default);

    /// <summary>Checks whether an Identity role exists.</summary>
    Task<bool> RoleExistsAsync(string roleId, CancellationToken cancellationToken = default);

    /// <summary>Checks whether an Identity user exists.</summary>
    Task<bool> UserExistsAsync(string userId, CancellationToken cancellationToken = default);

    /// <summary>Gets the permission names granted to a role.</summary>
    Task<IReadOnlyList<string>> GetRolePermissionNamesAsync(string roleId, CancellationToken cancellationToken = default);

    /// <summary>Gets the permission names directly granted to a user.</summary>
    Task<IReadOnlyList<string>> GetUserGrantsAsync(string userId, CancellationToken cancellationToken = default);

    /// <summary>Gets the permission names explicitly denied to a user.</summary>
    Task<IReadOnlyList<string>> GetUserDenialsAsync(string userId, CancellationToken cancellationToken = default);

    /// <summary>Gets the Identity role identifiers assigned to a user.</summary>
    Task<IReadOnlyList<string>> GetUserRoleIdsAsync(string userId, CancellationToken cancellationToken = default);

    /// <summary>Assigns a permission to a role, ignoring an existing assignment.</summary>
    Task AssignToRoleAsync(string roleId, int permissionId, CancellationToken cancellationToken = default);

    /// <summary>Revokes a permission from a role.</summary>
    Task RevokeFromRoleAsync(string roleId, int permissionId, CancellationToken cancellationToken = default);

    /// <summary>Creates or updates a direct user grant or denial.</summary>
    Task SetUserPermissionAsync(string userId, int permissionId, bool isDenied, CancellationToken cancellationToken = default);

    /// <summary>Removes a direct user grant or denial.</summary>
    Task RevokeFromUserAsync(string userId, int permissionId, CancellationToken cancellationToken = default);
}
