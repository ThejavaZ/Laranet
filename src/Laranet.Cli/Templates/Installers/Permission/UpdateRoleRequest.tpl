using System.ComponentModel.DataAnnotations;

namespace {{Namespace}}.App.Http.Requests;

/// <summary>Payload for renaming a role.</summary>
public sealed record UpdateRoleRequest
{
    [Required]
    [MaxLength(100)]
    public string Name { get; init; } = string.Empty;
}
