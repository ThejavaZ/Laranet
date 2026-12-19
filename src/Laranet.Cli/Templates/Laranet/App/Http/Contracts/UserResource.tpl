using {{RootNamespace}}.Models;

namespace {{RootNamespace}}.App.Http.Contracts;

/// <summary>
/// What the API exposes about a user.
/// </summary>
/// <remarks>
/// STUB — replace with the responses your endpoints return.
/// Never maps the entity directly: <c>PasswordHash</c>, <c>SecurityStamp</c>, and the
/// audit columns must not reach the response. This record is the boundary that
/// guarantees they do not.
/// </remarks>
public sealed record UserResource
{
    /// <summary>Identity key. Not a public identifier; use <see cref="Uuid"/>.</summary>
    public string Id { get; init; } = string.Empty;

    /// <summary>Public identifier, safe to expose and to put in URLs.</summary>
    public Guid Uuid { get; init; }

    public string Name { get; init; } = string.Empty;

    public string Email { get; init; } = string.Empty;

    public bool Status { get; init; }

    public DateTimeOffset CreatedAt { get; init; }

    /// <summary>
    /// Projects a domain user onto the public surface.
    /// </summary>
    public static UserResource FromEntity(User entity) => new()
    {
        Id = entity.Id,
        Uuid = entity.UUID,
        Name = entity.Name ?? string.Empty,
        Email = entity.Email ?? string.Empty,
        Status = entity.Status,
        CreatedAt = entity.CreatedAt,
    };
}
