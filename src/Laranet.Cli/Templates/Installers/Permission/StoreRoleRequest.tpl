using System.ComponentModel.DataAnnotations;

namespace {{Namespace}}.App.Http.Requests;

/// <summary>Payload for creating a role.</summary>
/// <remarks>
/// A request exists so the client cannot set fields the endpoint does not accept.
/// </remarks>
public sealed record StoreRoleRequest
{
    [Required]
    [MaxLength(100)]
    public string Name { get; init; } = string.Empty;
}
