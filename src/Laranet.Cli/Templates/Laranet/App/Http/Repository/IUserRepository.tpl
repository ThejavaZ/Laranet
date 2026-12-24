using {{RootNamespace}}.Common;
using {{RootNamespace}}.Models;
using Laranet.Data.Pagination;

namespace {{RootNamespace}}.App.Http.Repository;

/// <summary>
/// Data access for <see cref="User"/>. Replace with your own pattern if the project
/// does not use repositories.
/// </summary>
public interface IUserRepository
{
    Task<User?> GetByIdAsync(string id, CancellationToken cancellationToken = default);

    Task<PagedResult<User>> ListAsync(PagedQuery query, CancellationToken cancellationToken = default);

    Task DeleteAsync(User user, CancellationToken cancellationToken = default);
}
