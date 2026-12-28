using System.ComponentModel.DataAnnotations;

namespace Laranet.MultiTenancy.Entities;

/// <summary>A tenant in the tenant catalog.</summary>
public sealed class Tenant
{
    /// <summary>Tenant identifier, used as the claim value and tenant column value.</summary>
    [Required]
    [MaxLength(100)]
    public string Id { get; set; } = string.Empty;

    /// <summary>Human-readable tenant name.</summary>
    [Required]
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    /// <summary>Optional URL-safe slug.</summary>
    [MaxLength(100)]
    public string? Slug { get; set; }

    /// <summary>Whether the tenant is active.</summary>
    public bool IsActive { get; set; } = true;
}
