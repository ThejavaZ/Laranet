using System.ComponentModel.DataAnnotations;

namespace {{Namespace}}.App.Http.Requests;

/// <summary>Payload for creating a permission.</summary>
public sealed record StorePermissionRequest
{
    [Required]
    [MaxLength(200)]
    public string Name { get; init; } = string.Empty;

    [MaxLength(500)]
    public string? Description { get; init; }
}
