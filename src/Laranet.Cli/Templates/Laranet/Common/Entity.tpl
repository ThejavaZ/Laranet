using System.ComponentModel.DataAnnotations;
using Laranet.EntityFrameworkCore.Conventions;

namespace {{RootNamespace}}.Common;

/// <summary>
/// Base class for domain entities. Timestamps and soft-delete flags are maintained by
/// the Laranet conventions registered in <c>Config/DatabaseConfig.cs</c>.
/// </summary>
public abstract class Entity : IAuditable, ISoftDeletable
{
    [Key]
    public int Id { get; set; }

    public Guid UUID { get; set; } = Guid.NewGuid();

    [MaxLength(100)]
    public string? Name { get; set; }

    [MaxLength(255)]
    public string? Description { get; set; }

    public bool Status { get; set; } = true;

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset? UpdatedAt { get; set; }

    public bool IsDeleted { get; set; }

    public DateTimeOffset? DeletedAt { get; set; }
}
