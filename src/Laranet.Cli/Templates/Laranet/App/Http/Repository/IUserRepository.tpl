using {{RootNamespace}}.Models;

namespace {{RootNamespace}}.App.Http.Repository;

/// <summary>
/// Data access for <see cref="User"/>. Replace with your own pattern if the project
/// does not use repositories.
/// </summary>
/// <remarks>STUB — replace with the data access your domain needs.</remarks>
public interface IUserRepository
{
    Task<User?> GetByIdAsync(string id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<User>> ListAsync(CancellationToken cancellationToken = default);

    Task DeleteAsync(User user, CancellationToken cancellationToken = default);
}
