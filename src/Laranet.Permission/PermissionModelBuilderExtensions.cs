using Laranet.Permission.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Laranet.Permission;

/// <summary>
/// Applies the EF Core model configuration for the three permission tables to the
/// consuming application's <see cref="DbContext"/>.
/// </summary>
public static class PermissionModelBuilderExtensions
{
    /// <summary>
    /// Configures <c>LaranetPermissions</c>, <c>LaranetRolePermissions</c>, and
    /// <c>LaranetUserPermissions</c>, including unique indexes and foreign keys to
    /// Identity's <c>AspNetRoles</c> and <c>AspNetUsers</c> tables.
    /// </summary>
    /// <param name="modelBuilder">The model builder from <c>OnModelCreating</c>.</param>
    /// <returns>The same model builder for chaining.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="modelBuilder"/> is <see langword="null"/>.
    /// </exception>
    public static ModelBuilder ApplyLaranetPermissions(this ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        modelBuilder.ApplyConfiguration(new PermissionConfiguration());
        modelBuilder.ApplyConfiguration(new RolePermissionConfiguration());
        modelBuilder.ApplyConfiguration(new UserPermissionConfiguration());

        return modelBuilder;
    }

    private sealed class PermissionConfiguration : IEntityTypeConfiguration<Entities.Permission>
    {
        public void Configure(EntityTypeBuilder<Entities.Permission> builder)
        {
            builder.ToTable("LaranetPermissions");
            builder.HasKey(permission => permission.Id);
            builder.Property(permission => permission.Name)
                .IsRequired()
                .HasMaxLength(200);
            builder.Property(permission => permission.Description)
                .HasMaxLength(500);
            builder.HasIndex(permission => permission.Name)
                .IsUnique();
        }
    }

    private sealed class RolePermissionConfiguration : IEntityTypeConfiguration<RolePermission>
    {
        public void Configure(EntityTypeBuilder<RolePermission> builder)
        {
            builder.ToTable("LaranetRolePermissions");
            builder.HasKey(rolePermission => new { rolePermission.RoleId, rolePermission.PermissionId });
            builder.HasOne<IdentityRole>()
                .WithMany()
                .HasForeignKey(rolePermission => rolePermission.RoleId)
                .OnDelete(DeleteBehavior.Cascade);
            builder.HasOne(rolePermission => rolePermission.Permission)
                .WithMany()
                .HasForeignKey(rolePermission => rolePermission.PermissionId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }

    private sealed class UserPermissionConfiguration : IEntityTypeConfiguration<UserPermission>
    {
        public void Configure(EntityTypeBuilder<UserPermission> builder)
        {
            builder.ToTable("LaranetUserPermissions");
            builder.HasKey(userPermission => new { userPermission.UserId, userPermission.PermissionId });
            builder.HasOne<IdentityUser>()
                .WithMany()
                .HasForeignKey(userPermission => userPermission.UserId)
                .OnDelete(DeleteBehavior.Cascade);
            builder.HasOne(userPermission => userPermission.Permission)
                .WithMany()
                .HasForeignKey(userPermission => userPermission.PermissionId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
