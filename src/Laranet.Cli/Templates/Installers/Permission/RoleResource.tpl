using Microsoft.AspNetCore.Identity;

namespace {{Namespace}}.App.Http.Contracts;

/// <summary>
/// What the API exposes about a role.
/// </summary>
/// <remarks>
/// Never maps the entity blindly: Identity columns such as <c>NormalizedName</c> and
/// <c>ConcurrencyStamp</c> are internal details that must not reach the response.
/// </remarks>
public sealed record RoleResource
{
    public string Id { get; init; } = string.Empty;

    public string Name { get; init; } = string.Empty;

    /// <summary>Projects an Identity role onto the public surface.</summary>
    public static RoleResource FromEntity(IdentityRole role) => new()
    {
        Id = role.Id,
        Name = role.Name ?? string.Empty,
    };
}
