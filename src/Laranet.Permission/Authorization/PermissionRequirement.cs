using Microsoft.AspNetCore.Authorization;

namespace Laranet.Permission.Authorization;

/// <summary>
/// Authorization requirement for a named permission, such as <c>students.view</c>.
/// </summary>
/// <param name="permissionName">The required permission name.</param>
public sealed class PermissionRequirement(string permissionName) : IAuthorizationRequirement
{
    /// <summary>The required permission name.</summary>
    public string PermissionName { get; } = Normalize(permissionName);

    private static string Normalize(string permissionName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(permissionName);

        return permissionName.Trim();
    }
}
