using Microsoft.AspNetCore.Authorization;

namespace Laranet.Permission.Authorization;

/// <summary>
/// Declares that the current user must hold the named permission. Implements
/// <see cref="IAuthorizeData"/>, so it works with native ASP.NET Core authorization and
/// the policy provider registered by <c>AddLaranetPermissions</c>.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
public sealed class PermissionAttribute : Attribute, IAuthorizeData
{
    /// <summary>
    /// Initializes a new instance for <paramref name="permissionName"/>.
    /// </summary>
    /// <param name="permissionName">The required permission name, e.g. <c>students.view</c>.</param>
    /// <exception cref="ArgumentException">
    /// <paramref name="permissionName"/> is null, empty, or whitespace.
    /// </exception>
    public PermissionAttribute(string permissionName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(permissionName);

        Policy = permissionName.Trim();
    }

    /// <inheritdoc />
    public string? Policy { get; set; }

    /// <inheritdoc />
    public string? Roles { get; set; }

    /// <inheritdoc />
    public string? AuthenticationSchemes { get; set; }
}
