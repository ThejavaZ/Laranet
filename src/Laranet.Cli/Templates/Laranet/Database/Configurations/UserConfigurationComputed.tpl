using {{RootNamespace}}.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace {{RootNamespace}}.Database.Configurations;

/// <summary>
/// Adds the domain columns and indexes to the Identity user table. Discovered by
/// <c>ApplyConfigurationsFromAssembly</c>, so nothing is registered by hand.
/// </summary>
/// <remarks>
/// STUB — replace with the configuration of your own entities. MySQL and MariaDB do not
/// support partial unique indexes, so the uniqueness rules use nullable active-row
/// columns: an active row stores its value and a soft-deleted row stores NULL, which
/// unique indexes ignore. <c>UserActiveColumnsInterceptor</c> keeps them in sync.
/// Keep that pattern whenever a unique value must survive soft delete.
/// </remarks>
public sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.Property(user => user.UUID);

        builder.HasIndex(user => user.UUID)
            .IsUnique();

        builder.Property<string?>("ActiveEmail")
            .HasMaxLength(256);

        builder.HasIndex("ActiveEmail")
            .IsUnique();

        // Identity makes NormalizedUserName unique without a filter. Turn that index
        // into a non-unique lookup and enforce active-row uniqueness through the
        // nullable active column below.
        builder.HasIndex(user => user.NormalizedUserName)
            .HasDatabaseName("UserNameIndex")
            .IsUnique(false);

        builder.Property<string?>("ActiveNormalizedUserName")
            .HasMaxLength(256);

        builder.HasIndex("ActiveNormalizedUserName")
            .IsUnique();

        builder.Property(user => user.Name)
            .HasMaxLength(100);

        builder.Property(user => user.Description)
            .HasMaxLength(255);
    }
}
