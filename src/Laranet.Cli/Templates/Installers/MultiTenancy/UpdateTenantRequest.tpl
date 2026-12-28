using System.ComponentModel.DataAnnotations;

namespace {{Namespace}}.App.Http.Requests;

/// <summary>Payload for updating a tenant's profile and active state.</summary>
public sealed record UpdateTenantRequest
{
    [Required]
    [MaxLength(200)]
    public string Name { get; init; } = string.Empty;

    [MaxLength(100)]
    public string? Slug { get; init; }

    public bool IsActive { get; init; } = true;
}
