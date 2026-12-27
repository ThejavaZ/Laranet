using {{Namespace}}.DbContexts;
using Laranet.Permission.Entities;
using Microsoft.EntityFrameworkCore;

namespace {{Namespace}}.App.Http.Repository;

/// <summary>
/// EF Core access to the permission catalog owned by <see cref="{{DbContext}}"/>.
/// </summary>
public sealed class PermissionRepository({{DbContext}} db) : IPermissionRepository
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<Permission>> ListAsync(
        CancellationToken cancellationToken = default) =>
        await db.Permissions
            .AsNoTracking()
            .OrderBy(permission => permission.Name)
            .ToArrayAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<Permission?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default) =>
        await db.Permissions
            .AsNoTracking()
            .FirstOrDefaultAsync(permission => permission.Id == id, cancellationToken);

    /// <inheritdoc />
    public async Task<Permission?> UpdateAsync(
        int id,
        string name,
        string? description,
        CancellationToken cancellationToken = default)
    {
        var permission = await db.Permissions
            .FirstOrDefaultAsync(existing => existing.Id == id, cancellationToken);

        if (permission is null)
        {
            return null;
        }

        permission.Name = name.Trim();
        permission.Description = string.IsNullOrWhiteSpace(description)
            ? null
            : description.Trim();

        await db.SaveChangesAsync(cancellationToken);

        return permission;
    }
}
