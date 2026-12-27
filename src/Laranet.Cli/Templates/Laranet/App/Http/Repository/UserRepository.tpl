using {{RootNamespace}}.Common;
using {{RootNamespace}}.DbContexts;
using {{RootNamespace}}.Models;
using Laranet.Data.Extensions;
using Laranet.Data.Pagination;
using Laranet.Data.Sorting;
using Laranet.EntityFrameworkCore.Extensions;
using Microsoft.EntityFrameworkCore;

namespace {{RootNamespace}}.App.Http.Repository;

/// <summary>
/// Data access for <see cref="User"/>. Replace with your own pattern if the project
/// does not use repositories.
/// </summary>
public sealed class UserRepository(AppDbContext db) : IUserRepository
{
    /// <summary>The properties allowed in <c>?sortBy=</c>.</summary>
    // DateTimeOffset ordering is rejected by SQLite. Keep the default list portable
    // across all five generated database providers.
    private static readonly string[] SortableProperties = ["Email", "Name"];

    public async Task<User?> GetByIdAsync(string id, CancellationToken cancellationToken = default) =>
        await db.Users
            .FirstOrDefaultAsync(user => user.Id == id, cancellationToken);

    public async Task<PagedResult<User>> ListAsync(
        PagedQuery query,
        CancellationToken cancellationToken = default)
    {
        var sortBy = query.SortBy is not null &&
            SortableProperties.Contains(query.SortBy, StringComparer.OrdinalIgnoreCase)
            ? query.SortBy
            : nameof(User.Email);
        var direction = query.SortDescending
            ? SortDirection.Descending
            : SortDirection.Ascending;

        return await db.Users
            .AsNoTracking()
            .Search(user => user.Email, query.Search)
            .OrderBy(sortBy, SortableProperties, direction)
            .PaginateAsync(
                query.Page,
                query.PageSize,
                PagedQuery.MaxPageSize,
                cancellationToken);
    }

    public async Task DeleteAsync(User user, CancellationToken cancellationToken = default)
    {
        // The Laranet soft-delete interceptor turns this into an UPDATE that sets
        // IsDeleted and DeletedAt instead of removing the row.
        db.Users.Remove(user);
        await db.SaveChangesAsync(cancellationToken);
    }
}
