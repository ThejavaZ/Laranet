using System.Linq.Expressions;
using Laranet.MultiTenancy.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace Laranet.MultiTenancy;

/// <summary>
/// Configures the tenant catalog and composes a tenant query filter onto entities
/// that explicitly declare a <c>TenantId</c> (or <c>CompanyId</c>) string property.
/// </summary>
public static class TenantModelBuilderExtensions
{
    /// <summary>
    /// Name of the EF Core query filter installed by this convention when no anonymous
    /// filter is already present. Named filters compose with other named filters
    /// (such as ADR-0009 soft delete).
    /// </summary>
    public const string TenantFilterKey = "LaranetTenant";

    /// <summary>
    /// Applies tenant conventions to <paramref name="modelBuilder"/>. Call from
    /// <c>OnModelCreating</c> alongside ADR-0009's soft-delete filter; both filters
    /// compose regardless of the order in which they are applied.
    /// </summary>
    /// <param name="modelBuilder">The model builder.</param>
    /// <param name="accessor">The singleton tenant context accessor used by query filters.</param>
    /// <param name="options">Optional multi-tenancy options.</param>
    /// <returns>The same model builder for chaining.</returns>
    /// <exception cref="ArgumentNullException">A required argument is <see langword="null"/>.</exception>
    public static ModelBuilder ApplyLaranetMultiTenancy(
        this ModelBuilder modelBuilder,
        ITenantContextAccessor accessor,
        MultiTenancyOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        ArgumentNullException.ThrowIfNull(accessor);

        modelBuilder.Entity<Tenant>(entity =>
        {
            entity.HasKey(tenant => tenant.Id);
            entity.Property(tenant => tenant.Id).HasMaxLength(100).IsRequired();
            entity.Property(tenant => tenant.Name).HasMaxLength(200).IsRequired();
            entity.Property(tenant => tenant.Slug).HasMaxLength(100);
            entity.HasIndex(tenant => tenant.Slug).IsUnique();
        });

        var aliases = TenantPropertyName.Resolve(options);
        var currentTenant = Expression.Property(
            Expression.Constant(accessor),
            nameof(ITenantContextAccessor.CurrentTenantId));

        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (entityType.ClrType == typeof(Tenant) ||
                entityType.IsOwned() ||
                entityType.BaseType is not null)
            {
                continue;
            }

            var property = aliases
                .Select(name => entityType.FindProperty(name))
                .FirstOrDefault(candidate =>
                    candidate is not null && candidate.ClrType == typeof(string));

            if (property is null)
            {
                continue;
            }

            var parameter = Expression.Parameter(entityType.ClrType, "entity");
            Expression tenantFilter = Expression.Equal(
                Expression.Property(parameter, property.Name),
                currentTenant);

            var anonymousFilter = entityType
                .GetDeclaredQueryFilters()
                .FirstOrDefault(filter => filter.IsAnonymous)
                ?.Expression;

            var entityBuilder = modelBuilder.Entity(entityType.ClrType);

            if (anonymousFilter is not null)
            {
                var existingBody = ReplaceParameter(
                    anonymousFilter.Body,
                    anonymousFilter.Parameters[0],
                    parameter);
                entityBuilder.HasQueryFilter(
                    Expression.Lambda(
                        Expression.AndAlso(existingBody, tenantFilter),
                        parameter));
            }
            else
            {
                entityBuilder.HasQueryFilter(
                    TenantFilterKey,
                    Expression.Lambda(tenantFilter, parameter));
            }
        }

        return modelBuilder;
    }

    private static Expression ReplaceParameter(
        Expression body,
        ParameterExpression source,
        ParameterExpression target) =>
        new ParameterReplacingVisitor(source, target).Visit(body) ?? body;

    private sealed class ParameterReplacingVisitor(
        ParameterExpression source,
        ParameterExpression target) : ExpressionVisitor
    {
        protected override Expression VisitParameter(ParameterExpression node) =>
            ReferenceEquals(node, source)
                ? target
                : base.VisitParameter(node);
    }
}
