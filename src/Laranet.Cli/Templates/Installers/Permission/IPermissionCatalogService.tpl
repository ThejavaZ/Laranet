using Laranet.Permission.Entities;

namespace {{Namespace}}.Services.Interfaces;

/// <summary>
/// Permission catalog use cases: reads and edits come from the repository, while
/// create and delete go through <c>IPermissionService</c> so the authorization cache
/// is invalidated.
/// </summary>
public interface IPermissionCatalogService
{
    Task<IReadOnlyList<Permission>> ListAsync(CancellationToken cancellationToken = default);

    Task<Permission?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<Permission> CreateAsync(
        string name,
        string? description,
        CancellationToken cancellationToken = default);

    Task<Permission?> UpdateAsync(
        int id,
        string name,
        string? description,
        CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default);
}
