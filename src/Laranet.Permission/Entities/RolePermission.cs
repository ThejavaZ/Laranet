namespace Laranet.Permission.Entities;

/// <summary>
/// Associates an ASP.NET Core Identity role with a <see cref="Permission"/>.
/// </summary>
public sealed class RolePermission
{
    /// <summary>The Identity role identifier (<c>AspNetRoles.Id</c>).</summary>
    public string RoleId { get; set; } = string.Empty;

    /// <summary>The permission identifier.</summary>
    public int PermissionId { get; set; }

    /// <summary>The granted permission.</summary>
    public Permission Permission { get; set; } = null!;
}
