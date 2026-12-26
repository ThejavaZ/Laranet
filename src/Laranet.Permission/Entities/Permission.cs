using System.ComponentModel.DataAnnotations;

namespace Laranet.Permission.Entities;

/// <summary>
/// A named permission, such as <c>students.view</c>.
/// </summary>
public sealed class Permission
{
    /// <summary>The primary key.</summary>
    public int Id { get; set; }

    /// <summary>The unique permission name.</summary>
    [Required]
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    /// <summary>An optional human-readable description.</summary>
    [MaxLength(500)]
    public string? Description { get; set; }
}
