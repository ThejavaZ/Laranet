using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Metadata;

namespace Laranet.EntityFrameworkCore.Conventions;

/// <summary>
/// Converts tracked deletions of entities that implement <see cref="ISoftDeletable"/>
/// into updates of the soft-delete flags.
/// </summary>
/// <remarks>
/// A soft delete only hides a row if the model also installs the query filter. Without
/// it the row is updated but still returned by every read, which is a silent
/// correctness bug rather than a crash. This interceptor therefore refuses to perform
/// the update when the filter is missing, so the mistake surfaces at the first delete
/// instead of at the first read afterwards.
/// </remarks>
internal sealed class SoftDeleteSaveChangesInterceptor(
    TimeProvider timeProvider) : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData,
        InterceptionResult<int> result)
    {
        Apply(eventData.Context, timeProvider.GetUtcNow());
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        Apply(eventData.Context, timeProvider.GetUtcNow());
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private static void Apply(DbContext? context, DateTimeOffset now)
    {
        if (context is null)
        {
            return;
        }

        foreach (var entry in context.ChangeTracker.Entries<ISoftDeletable>())
        {
            if (entry.State != EntityState.Deleted)
            {
                continue;
            }

            EnsureQueryFilterInstalled(context, entry.Entity.GetType());

            entry.Entity.IsDeleted = true;
            entry.Entity.DeletedAt = now;

            if (entry.Entity is IAuditable auditable)
            {
                auditable.UpdatedAt = now;
            }

            entry.State = EntityState.Modified;
        }
    }

    private static void EnsureQueryFilterInstalled(DbContext context, Type entityType)
    {
        // When the type is not in the model (a dynamic proxy, for instance) there is
        // nothing to check and no safe conclusion to draw, so stay out of the way.
        var modelEntityType = context.Model.FindEntityType(entityType);

        if (modelEntityType is null)
        {
            return;
        }

        var hasFilter = modelEntityType
            .GetDeclaredQueryFilters()
            .Any(filter => filter.Expression is not null &&
                ReferencesSoftDelete(filter.Expression));

        if (!hasFilter)
        {
            throw new InvalidOperationException(
                $"The entity '{entityType.Name}' implements ISoftDeletable but the model " +
                "has no soft-delete query filter, so deleted rows would still be returned " +
                "by reads. Call modelBuilder.ApplySoftDeleteQueryFilters() in " +
                "DbContext.OnModelCreating.");
        }
    }

    private static bool ReferencesSoftDelete(Expression expression)
    {
        var visitor = new SoftDeleteMemberVisitor();
        visitor.Visit(expression);
        return visitor.Found;
    }

    private sealed class SoftDeleteMemberVisitor : ExpressionVisitor
    {
        public bool Found { get; private set; }

        protected override Expression VisitMember(MemberExpression node)
        {
            if (node.Member.Name == nameof(ISoftDeletable.IsDeleted))
            {
                Found = true;
            }

            return base.VisitMember(node);
        }
    }
}
