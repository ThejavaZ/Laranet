namespace Laranet.Permission;

/// <summary>Options for the Laranet permission integration.</summary>
public sealed class PermissionOptions
{
    /// <summary>
    /// Whether policy names that are not explicitly registered in
    /// <c>AuthorizationOptions</c> are interpreted as permission names.
    /// Defaults to <see langword="true"/>.
    /// </summary>
    public bool AllowConventionalPolicies { get; set; } = true;
}
