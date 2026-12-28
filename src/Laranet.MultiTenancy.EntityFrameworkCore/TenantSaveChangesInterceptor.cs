using Laranet.MultiTenancy.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Options;

namespace Laranet.MultiTenancy;

/// <summary>
/// Validates that writes to tenant-scoped entities match <see cref="ITenantContext"/>.
/// New entities can optionally be stamped from the context when
/// <see cref="MultiTenancyOptions.StampNewEntities"/> is enabled.
/// </summary>
/// <param name="context">The scoped tenant context.</param>
/// <param name="options">The configured multi-tenancy options.</param>
public sealed class TenantSaveChangesInterceptor(
    ITenantContext context,
    IOptions<MultiTenancyOptions> options) : SaveChangesInterceptor
{
    /// <inheritdoc />
    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData,
        InterceptionResult<int> result)
    {
        Validate(eventData.Context);

        return base.SavingChanges(eventData, result);
    }

    /// <inheritdoc />
    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        Validate(eventData.Context);

        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private void Validate(DbContext? dbContext)
    {
        if (dbContext is null)
        {
            return;
        }

        var tenantId = context.TenantId;
        var settings = options.Value;
        var aliases = TenantPropertyName.Resolve(settings);

        foreach (var entry in dbContext.ChangeTracker.Entries())
        {
            if (entry.State is not (EntityState.Added or EntityState.Modified) ||
                entry.Entity is Tenant)
            {
                continue;
            }

            var property = aliases
                .Select(name => entry.Metadata.FindProperty(name))
                .FirstOrDefault(candidate =>
                    candidate is not null && candidate.ClrType == typeof(string));

            if (property is null)
            {
                continue;
            }

            var current = entry.Property(property.Name).CurrentValue as string;

            if (entry.State == EntityState.Added &&
                string.IsNullOrWhiteSpace(current) &&
                settings.StampNewEntities &&
                tenantId is not null)
            {
                entry.Property(property.Name).CurrentValue = tenantId;
                continue;
            }

            if (tenantId is null ||
                !string.Equals(current, tenantId, StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    $"Entity '{entry.Metadata.DisplayName()}' belongs to tenant " +
                    $"'{current ?? "(none)"}', which does not match the resolved tenant " +
                    $"'{tenantId ?? "(none)"}'.");
            }
        }
    }
}
