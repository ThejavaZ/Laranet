using System.ComponentModel.DataAnnotations;
using Laranet.EntityFrameworkCore.Conventions;
using Microsoft.AspNetCore.Identity;

namespace {{RootNamespace}}.Models;

/// <summary>
/// Application user. Identity owns the credentials and the <c>AspNetUsers</c> table;
/// the domain fields live on that same row so there is no second user table to keep in
/// sync.
/// </summary>
/// <remarks>
/// STUB — replace with the fields your domain needs. The inherited Identity columns
/// (password hash, security stamp, lockout counters) remain the single source of truth
/// for credentials; never copy a password or token onto this type.
/// </remarks>
public class User : IdentityUser, IAuditable, ISoftDeletable
{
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
