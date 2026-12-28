using System.ComponentModel.DataAnnotations;

namespace {{Namespace}}.App.Http.Requests;

/// <summary>Payload for creating a tenant in the catalog.</summary>
public sealed record StoreTenantRequest
{
    [Required]
    [MaxLength(100)]
    public string Id { get; init; } = string.Empty;

    [Required]
    [MaxLength(200)]
    public string Name { get; init; } = string.Empty;

    [MaxLength(100)]
    public string? Slug { get; init; }
}
