using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Laranet.Permission;

/// <summary>
/// EF Core read-only implementation of <see cref="IPermissionInspectionService"/>.
/// Each table is capped to avoid dumping large datasets; token values are masked.
/// </summary>
/// <typeparam name="TContext">The application's Identity DbContext.</typeparam>
/// <param name="db">The application's DbContext.</param>
public sealed class EfCorePermissionInspectionService<TContext>(TContext db)
    : IPermissionInspectionService
    where TContext : DbContext, IPermissionDbContext
{
    /// <summary>Maximum rows returned per table.</summary>
    public const int MaxRowsPerTable = 200;

    /// <inheritdoc />
    public async Task<IdentityInspectionSnapshot> GetSnapshotAsync(
        CancellationToken cancellationToken = default)
    {
        return new IdentityInspectionSnapshot
        {
            Roles = await db.Set<IdentityRole>().AsNoTracking()
                .OrderBy(role => role.Name)
                .Take(MaxRowsPerTable)
                .Select(role => new RoleSnapshot(role.Id, role.Name))
                .ToArrayAsync(cancellationToken),
            RoleClaims = await db.Set<IdentityRoleClaim<string>>().AsNoTracking()
                .Take(MaxRowsPerTable)
                .Select(claim => new RoleClaimSnapshot(
                    claim.Id, claim.RoleId, claim.ClaimType, claim.ClaimValue))
                .ToArrayAsync(cancellationToken),
            UserRoles = await db.Set<IdentityUserRole<string>>().AsNoTracking()
                .Take(MaxRowsPerTable)
                .Select(link => new UserRoleSnapshot(link.UserId, link.RoleId))
                .ToArrayAsync(cancellationToken),
            UserClaims = await db.Set<IdentityUserClaim<string>>().AsNoTracking()
                .Take(MaxRowsPerTable)
                .Select(claim => new UserClaimSnapshot(
                    claim.Id, claim.UserId, claim.ClaimType, claim.ClaimValue))
                .ToArrayAsync(cancellationToken),
            UserLogins = await db.Set<IdentityUserLogin<string>>().AsNoTracking()
                .Take(MaxRowsPerTable)
                .Select(login => new UserLoginSnapshot(
                    login.UserId,
                    login.LoginProvider,
                    login.ProviderKey,
                    login.ProviderDisplayName))
                .ToArrayAsync(cancellationToken),
            UserTokens = await db.Set<IdentityUserToken<string>>().AsNoTracking()
                .Take(MaxRowsPerTable)
                .Select(token => new UserTokenSnapshot(
                    token.UserId,
                    token.LoginProvider,
                    token.Name,
                    "***"))
                .ToArrayAsync(cancellationToken),
            Permissions = await db.Permissions.AsNoTracking()
                .OrderBy(permission => permission.Name)
                .Take(MaxRowsPerTable)
                .Select(permission => new PermissionSnapshot(
                    permission.Id, permission.Name, permission.Description))
                .ToArrayAsync(cancellationToken),
            RolePermissions = await db.RolePermissions.AsNoTracking()
                .Take(MaxRowsPerTable)
                .Select(link => new RolePermissionSnapshot(
                    link.RoleId, link.PermissionId, link.Permission.Name))
                .ToArrayAsync(cancellationToken),
            UserPermissions = await db.UserPermissions.AsNoTracking()
                .Take(MaxRowsPerTable)
                .Select(link => new UserPermissionSnapshot(
                    link.UserId, link.PermissionId, link.Permission.Name, link.IsDenied))
                .ToArrayAsync(cancellationToken),
        };
    }
}
