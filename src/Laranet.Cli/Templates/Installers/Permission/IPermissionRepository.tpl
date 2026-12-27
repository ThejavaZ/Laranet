using Laranet.Permission.Entities;

namespace {{Namespace}}.App.Http.Repository;

/// <summary>
/// Application-owned reads and description edits for the permission catalog.
/// </summary>
/// <remarks>
/// Mutations that change authorization outcomes (create, delete, assignments) are
/// deliberately absent: they go through <c>IPermissionService</c>, which invalidates
/// the effective-permission cache. Writing those tables here would leave stale
/// authorizations behind.
/// </remarks>
public interface IPermissionRepository
{
    Task<IReadOnlyList<Permission>> ListAsync(CancellationToken cancellationToken = default);

    Task<Permission?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<Permission?> UpdateAsync(
        int id,
        string name,
        string? description,
        CancellationToken cancellationToken = default);
}
