namespace Laranet.Permission;

/// <summary>
/// Read-only inspection of Identity and permission tables. Sensitive token values are
/// always masked.
/// </summary>
public interface IPermissionInspectionService
{
    /// <summary>Gets a capped, read-only snapshot of roles, assignments, and claims.</summary>
    Task<IdentityInspectionSnapshot> GetSnapshotAsync(
        CancellationToken cancellationToken = default);
}

/// <summary>Read-only snapshot of Identity and Laranet permission data.</summary>
public sealed class IdentityInspectionSnapshot
{
    /// <summary>Identity roles.</summary>
    public IReadOnlyList<RoleSnapshot> Roles { get; init; } = [];

    /// <summary>Claims attached to roles.</summary>
    public IReadOnlyList<RoleClaimSnapshot> RoleClaims { get; init; } = [];

    /// <summary>User-to-role assignments.</summary>
    public IReadOnlyList<UserRoleSnapshot> UserRoles { get; init; } = [];

    /// <summary>Claims attached directly to users.</summary>
    public IReadOnlyList<UserClaimSnapshot> UserClaims { get; init; } = [];

    /// <summary>External login links.</summary>
    public IReadOnlyList<UserLoginSnapshot> UserLogins { get; init; } = [];

    /// <summary>Authentication tokens; values are always masked.</summary>
    public IReadOnlyList<UserTokenSnapshot> UserTokens { get; init; } = [];

    /// <summary>Laranet permission catalog.</summary>
    public IReadOnlyList<PermissionSnapshot> Permissions { get; init; } = [];

    /// <summary>Role-to-permission assignments.</summary>
    public IReadOnlyList<RolePermissionSnapshot> RolePermissions { get; init; } = [];

    /// <summary>Direct user grants and denials.</summary>
    public IReadOnlyList<UserPermissionSnapshot> UserPermissions { get; init; } = [];
}

/// <summary>Identity role row.</summary>
public sealed record RoleSnapshot(string Id, string? Name);

/// <summary>Identity role claim row.</summary>
public sealed record RoleClaimSnapshot(int Id, string RoleId, string? ClaimType, string? ClaimValue);

/// <summary>Identity user-role row.</summary>
public sealed record UserRoleSnapshot(string UserId, string RoleId);

/// <summary>Identity user claim row.</summary>
public sealed record UserClaimSnapshot(int Id, string UserId, string? ClaimType, string? ClaimValue);

/// <summary>Identity external login row.</summary>
public sealed record UserLoginSnapshot(string UserId, string? LoginProvider, string? ProviderKey, string? ProviderDisplayName);

/// <summary>Identity user token row; <see cref="Value"/> is always masked.</summary>
public sealed record UserTokenSnapshot(string UserId, string? LoginProvider, string? Name, string Value);

/// <summary>Laranet permission catalog row.</summary>
public sealed record PermissionSnapshot(int Id, string Name, string? Description);

/// <summary>Role-to-permission row.</summary>
public sealed record RolePermissionSnapshot(string RoleId, int PermissionId, string PermissionName);

/// <summary>Direct user permission grant or denial.</summary>
public sealed record UserPermissionSnapshot(string UserId, int PermissionId, string PermissionName, bool IsDenied);
