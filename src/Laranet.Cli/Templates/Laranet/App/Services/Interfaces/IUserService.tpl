using {{RootNamespace}}.Common;
using {{RootNamespace}}.Models;
using Laranet.Data.Pagination;

namespace {{RootNamespace}}.Services.Interfaces;

/// <summary>
/// User use cases. Signatures take primitives rather than HTTP payloads so the same
/// service can serve a controller, a worker, or a console command.
/// </summary>
public interface IUserService
{
    Task<User?> GetByIdAsync(string id, CancellationToken cancellationToken = default);

    Task<PagedResult<User>> ListAsync(PagedQuery query, CancellationToken cancellationToken = default);

    Task<User> CreateAsync(
        string name,
        string email,
        CancellationToken cancellationToken = default);

    Task<User?> UpdateAsync(
        string id,
        string name,
        string email,
        bool status,
        CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(string id, CancellationToken cancellationToken = default);
}
