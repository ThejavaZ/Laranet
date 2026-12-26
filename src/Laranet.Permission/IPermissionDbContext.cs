using Laranet.Permission.Entities;
using Microsoft.EntityFrameworkCore;

namespace Laranet.Permission;

/// <summary>
/// Contract implemented by an application's <c>IdentityDbContext</c> to persist
/// Laranet permissions alongside its existing Identity tables.
/// </summary>
public interface IPermissionDbContext
{
    /// <summary>Permission catalog.</summary>
    DbSet<Entities.Permission> Permissions { get; }

    /// <summary>Role-to-permission assignments.</summary>
    DbSet<RolePermission> RolePermissions { get; }

    /// <summary>Direct user grants and denials.</summary>
    DbSet<UserPermission> UserPermissions { get; }
}
