using {{RootNamespace}}.DbContexts;
using {{RootNamespace}}.Models;
using Microsoft.EntityFrameworkCore;

namespace {{RootNamespace}}.App.Http.Repository;

/// <summary>
/// Data access for <see cref="User"/>. Replace with your own pattern if the project
/// does not use repositories.
/// </summary>
/// <remarks>STUB — replace with the data access your domain needs.</remarks>
public sealed class UserRepository(AppDbContext db) : IUserRepository
{
    public async Task<User?> GetByIdAsync(string id, CancellationToken cancellationToken = default) =>
        await db.Users
            .FirstOrDefaultAsync(user => user.Id == id, cancellationToken);

    public async Task<IReadOnlyList<User>> ListAsync(CancellationToken cancellationToken = default) =>
        await db.Users
            .AsNoTracking()
            .OrderBy(user => user.Id)
            .ToListAsync(cancellationToken);

    public async Task DeleteAsync(User user, CancellationToken cancellationToken = default)
    {
        // The Laranet soft-delete interceptor turns this into an UPDATE that sets
        // IsDeleted and DeletedAt instead of removing the row.
        db.Users.Remove(user);
        await db.SaveChangesAsync(cancellationToken);
    }
}
