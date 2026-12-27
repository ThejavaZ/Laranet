using {{Namespace}}.App.Http.Repository;
using {{Namespace}}.Services.Interfaces;
using Laranet.Permission;
using Laranet.Permission.Entities;

namespace {{Namespace}}.Services;

/// <summary>
/// Permission catalog use cases. Create and delete delegate to
/// <see cref="IPermissionService"/> because only it invalidates the
/// effective-permission cache; reads and description edits use the repository.
/// </summary>
public sealed class PermissionCatalogService(
    IPermissionRepository repository,
    IPermissionService permissions) : IPermissionCatalogService
{
    /// <inheritdoc />
    public Task<IReadOnlyList<Permission>> ListAsync(
        CancellationToken cancellationToken = default) =>
        repository.ListAsync(cancellationToken);

    /// <inheritdoc />
    public Task<Permission?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default) =>
        repository.GetByIdAsync(id, cancellationToken);

    /// <inheritdoc />
    public Task<Permission> CreateAsync(
        string name,
        string? description,
        CancellationToken cancellationToken = default) =>
        permissions.CreatePermissionAsync(name, description, cancellationToken);

    /// <inheritdoc />
    public Task<Permission?> UpdateAsync(
        int id,
        string name,
        string? description,
        CancellationToken cancellationToken = default) =>
        repository.UpdateAsync(id, name, description, cancellationToken);

    /// <inheritdoc />
    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var permission = await repository.GetByIdAsync(id, cancellationToken);

        if (permission is null)
        {
            return false;
        }

        await permissions.DeletePermissionAsync(permission.Name, cancellationToken);

        return true;
    }
}
