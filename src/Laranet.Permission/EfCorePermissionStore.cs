using Laranet.Permission.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Laranet.Permission;

/// <summary>
/// EF Core implementation of <see cref="IPermissionStore"/> over an application's
/// <see cref="IPermissionDbContext"/>.
/// </summary>
/// <typeparam name="TContext">The application's Identity DbContext.</typeparam>
/// <param name="db">The application's DbContext.</param>
public sealed class EfCorePermissionStore<TContext>(TContext db) : IPermissionStore
    where TContext : DbContext, IPermissionDbContext
{
    /// <inheritdoc />
    public Task<Entities.Permission?> FindByNameAsync(
        string name,
        CancellationToken cancellationToken = default) =>
        db.Permissions.AsNoTracking()
            .FirstOrDefaultAsync(permission => permission.Name == name, cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<Entities.Permission>> GetAllAsync(
        CancellationToken cancellationToken = default) =>
        await db.Permissions.AsNoTracking()
            .OrderBy(permission => permission.Name)
            .ToArrayAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<Entities.Permission> CreateAsync(
        string name,
        string? description,
        CancellationToken cancellationToken = default)
    {
        var permission = new Entities.Permission
        {
            Name = name,
            Description = description,
        };

        db.Permissions.Add(permission);
        await db.SaveChangesAsync(cancellationToken);

        return permission;
    }

    /// <inheritdoc />
    public async Task DeleteAsync(
        Entities.Permission permission,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        await db.RolePermissions
            .Where(link => link.PermissionId == permission.Id)
            .ExecuteDeleteAsync(cancellationToken);
        await db.UserPermissions
            .Where(link => link.PermissionId == permission.Id)
            .ExecuteDeleteAsync(cancellationToken);
        await db.Permissions
            .Where(candidate => candidate.Id == permission.Id)
            .ExecuteDeleteAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);
    }

    /// <inheritdoc />
    public Task<bool> RoleExistsAsync(string roleId, CancellationToken cancellationToken = default) =>
        db.Set<IdentityRole>().AnyAsync(role => role.Id == roleId, cancellationToken);

    /// <inheritdoc />
    public Task<bool> UserExistsAsync(string userId, CancellationToken cancellationToken = default) =>
        db.Set<IdentityUser>().AnyAsync(user => user.Id == userId, cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<string>> GetRolePermissionNamesAsync(
        string roleId,
        CancellationToken cancellationToken = default) =>
        await db.RolePermissions.AsNoTracking()
            .Where(link => link.RoleId == roleId)
            .Select(link => link.Permission.Name)
            .ToArrayAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<string>> GetUserGrantsAsync(
        string userId,
        CancellationToken cancellationToken = default) =>
        await db.UserPermissions.AsNoTracking()
            .Where(link => link.UserId == userId && !link.IsDenied)
            .Select(link => link.Permission.Name)
            .ToArrayAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<string>> GetUserDenialsAsync(
        string userId,
        CancellationToken cancellationToken = default) =>
        await db.UserPermissions.AsNoTracking()
            .Where(link => link.UserId == userId && link.IsDenied)
            .Select(link => link.Permission.Name)
            .ToArrayAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<string>> GetUserRoleIdsAsync(
        string userId,
        CancellationToken cancellationToken = default) =>
        await db.Set<IdentityUserRole<string>>().AsNoTracking()
            .Where(link => link.UserId == userId)
            .Select(link => link.RoleId)
            .ToArrayAsync(cancellationToken);

    /// <inheritdoc />
    public async Task AssignToRoleAsync(
        string roleId,
        int permissionId,
        CancellationToken cancellationToken = default)
    {
        if (await db.RolePermissions.AnyAsync(
                link => link.RoleId == roleId && link.PermissionId == permissionId,
                cancellationToken))
        {
            return;
        }

        db.RolePermissions.Add(new RolePermission { RoleId = roleId, PermissionId = permissionId });
        await db.SaveChangesAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task RevokeFromRoleAsync(
        string roleId,
        int permissionId,
        CancellationToken cancellationToken = default)
    {
        var link = await db.RolePermissions.FirstOrDefaultAsync(
            candidate => candidate.RoleId == roleId && candidate.PermissionId == permissionId,
            cancellationToken);

        if (link is null)
        {
            return;
        }

        db.RolePermissions.Remove(link);
        await db.SaveChangesAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task SetUserPermissionAsync(
        string userId,
        int permissionId,
        bool isDenied,
        CancellationToken cancellationToken = default)
    {
        var link = await db.UserPermissions.FirstOrDefaultAsync(
            candidate => candidate.UserId == userId && candidate.PermissionId == permissionId,
            cancellationToken);

        if (link is null)
        {
            db.UserPermissions.Add(new UserPermission
            {
                UserId = userId,
                PermissionId = permissionId,
                IsDenied = isDenied,
            });
        }
        else
        {
            link.IsDenied = isDenied;
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task RevokeFromUserAsync(
        string userId,
        int permissionId,
        CancellationToken cancellationToken = default)
    {
        var link = await db.UserPermissions.FirstOrDefaultAsync(
            candidate => candidate.UserId == userId && candidate.PermissionId == permissionId,
            cancellationToken);

        if (link is null)
        {
            return;
        }

        db.UserPermissions.Remove(link);
        await db.SaveChangesAsync(cancellationToken);
    }
}
