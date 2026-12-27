using System.ComponentModel.DataAnnotations;

namespace {{Namespace}}.App.Http.Requests;

/// <summary>Payload for editing a permission.</summary>
public sealed record UpdatePermissionRequest
{
    [Required]
    [MaxLength(200)]
    public string Name { get; init; } = string.Empty;

    [MaxLength(500)]
    public string? Description { get; init; }
}
