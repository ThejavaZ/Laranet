namespace Laranet.Permission.Entities;

/// <summary>
/// A direct grant or explicit denial assigned to a user, independent of their roles.
/// </summary>
public sealed class UserPermission
{
    /// <summary>The Identity user identifier (<c>AspNetUsers.Id</c>).</summary>
    public string UserId { get; set; } = string.Empty;

    /// <summary>The permission identifier.</summary>
    public int PermissionId { get; set; }

    /// <summary>
    /// When <see langword="true"/>, this entry denies the permission and overrides
    /// grants inherited from roles or granted directly to the user.
    /// </summary>
    public bool IsDenied { get; set; }

    /// <summary>The granted or denied permission.</summary>
    public Permission Permission { get; set; } = null!;
}
