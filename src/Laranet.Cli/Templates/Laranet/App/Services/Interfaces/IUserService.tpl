using {{RootNamespace}}.Models;

namespace {{RootNamespace}}.Services.Interfaces;

/// <summary>
/// User use cases. Signatures take primitives rather than HTTP payloads so the same
/// service can serve a controller, a worker, or a console command.
/// </summary>
/// <remarks>STUB — replace with the use cases your domain needs.</remarks>
public interface IUserService
{
    Task<User?> GetByIdAsync(string id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<User>> ListAsync(CancellationToken cancellationToken = default);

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
