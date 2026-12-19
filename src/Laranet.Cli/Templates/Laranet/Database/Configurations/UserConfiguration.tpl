using {{RootNamespace}}.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace {{RootNamespace}}.Database.Configurations;

/// <summary>
/// Adds the domain columns and indexes to the Identity user table. Discovered by
/// <c>ApplyConfigurationsFromAssembly</c>, so nothing is registered by hand.
/// </summary>
/// <remarks>
/// STUB — replace with the configuration of your own entities. Keep the filtered
/// unique index pattern: an unfiltered unique index makes a soft-deleted value
/// permanently unusable because the row keeps its value.
/// </remarks>
public sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.Property(user => user.UUID);

        builder.HasIndex(user => user.UUID)
            .IsUnique();

        // The filter is SQL Server syntax; PostgreSQL uses a partial index
        // ("IsDeleted" = false) and MySQL needs a generated column or a composite key.
        builder.HasIndex(user => user.Email)
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");

        // Identity makes NormalizedUserName unique without a filter, so a
        // soft-deleted account would keep its address occupied forever. Override that
        // index with the same filter.
        builder.HasIndex(user => user.NormalizedUserName)
            .HasDatabaseName("UserNameIndex")
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");

        builder.Property(user => user.Name)
            .HasMaxLength(100);

        builder.Property(user => user.Description)
            .HasMaxLength(255);
    }
}
