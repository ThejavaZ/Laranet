using Laranet.Permission.Entities;

namespace {{Namespace}}.App.Http.Contracts;

/// <summary>
/// What the API exposes about a permission.
/// </summary>
public sealed record PermissionResource
{
    public int Id { get; init; }

    public string Name { get; init; } = string.Empty;

    public string? Description { get; init; }

    /// <summary>Projects a permission onto the public surface.</summary>
    public static PermissionResource FromEntity(Permission permission) => new()
    {
        Id = permission.Id,
        Name = permission.Name,
        Description = permission.Description,
    };
}
