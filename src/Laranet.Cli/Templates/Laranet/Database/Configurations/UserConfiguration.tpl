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

        // Only active rows take part in the uniqueness rules. A soft-deleted row keeps
        // its email and normalized username, so without the filter the address could
        // never be registered again.
        builder.HasIndex(user => user.Email)
            .IsUnique()
            .HasFilter("{{SoftDeleteFilter}}");

        builder.HasIndex(user => user.NormalizedUserName)
            .HasDatabaseName("UserNameIndex")
            .IsUnique()
            .HasFilter("{{SoftDeleteFilter}}");

        builder.Property(user => user.Name)
            .HasMaxLength(100);

        builder.Property(user => user.Description)
            .HasMaxLength(255);
    }
}
