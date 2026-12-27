using Microsoft.AspNetCore.Identity;

namespace {{Namespace}}.Services.Interfaces;

/// <summary>
/// Role use cases. Signatures take primitives rather than HTTP payloads so the same
/// service can serve a controller, a worker, or a console command.
/// </summary>
public interface IRoleService
{
    Task<IReadOnlyList<IdentityRole>> ListAsync(CancellationToken cancellationToken = default);

    Task<IdentityRole?> GetByIdAsync(string id, CancellationToken cancellationToken = default);

    Task<IdentityRole> CreateAsync(string name, CancellationToken cancellationToken = default);

    Task<IdentityRole?> UpdateAsync(
        string id,
        string name,
        CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(string id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<string>> GetPermissionNamesAsync(
        string roleId,
        CancellationToken cancellationToken = default);

    Task AssignPermissionAsync(
        string roleId,
        string permissionName,
        CancellationToken cancellationToken = default);

    Task RevokePermissionAsync(
        string roleId,
        string permissionName,
        CancellationToken cancellationToken = default);
}
