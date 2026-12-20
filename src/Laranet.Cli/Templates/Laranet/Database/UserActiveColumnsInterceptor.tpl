using {{RootNamespace}}.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace {{RootNamespace}}.Database;

/// <summary>
/// Keeps the active-row unique columns of <see cref="User"/> in sync for MySQL and
/// MariaDB, which do not support partial unique indexes.
/// </summary>
/// <remarks>
/// Registered after the Laranet soft-delete interceptor so it sees the final
/// <c>IsDeleted</c> value. Active rows store their email and normalized username in
/// the indexed columns; soft-deleted rows store NULL, which unique indexes ignore.
/// </remarks>
public sealed class UserActiveColumnsInterceptor : SaveChangesInterceptor
{
    /// <inheritdoc />
    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData,
        InterceptionResult<int> result)
    {
        Synchronize(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    /// <inheritdoc />
    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        Synchronize(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private static void Synchronize(DbContext? context)
    {
        if (context is null)
        {
            return;
        }

        foreach (var entry in context.ChangeTracker.Entries<User>())
        {
            if (entry.State is not (
                EntityState.Added or EntityState.Modified or EntityState.Deleted))
            {
                continue;
            }

            var active = !entry.Entity.IsDeleted && entry.State != EntityState.Deleted;

            entry.Property("ActiveEmail").CurrentValue =
                active ? entry.Entity.Email : null;
            entry.Property("ActiveNormalizedUserName").CurrentValue =
                active ? entry.Entity.NormalizedUserName : null;
        }
    }
}
