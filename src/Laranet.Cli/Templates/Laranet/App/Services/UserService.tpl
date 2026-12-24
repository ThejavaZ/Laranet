using {{RootNamespace}}.App.Http.Repository;
using {{RootNamespace}}.Common;
using {{RootNamespace}}.Models;
using {{RootNamespace}}.Services.Interfaces;
using Laranet.Data.Pagination;
using Microsoft.AspNetCore.Identity;

namespace {{RootNamespace}}.Services;

/// <summary>
/// User use cases. Business rules live here, not in the controllers.
/// </summary>
/// <remarks>
/// STUB — replace with the use cases your domain needs. Identity owns the normalized
/// email and username columns, so writes go through <see cref="UserManager{TUser}"/>.
/// </remarks>
public sealed class UserService(
    IUserRepository repository,
    UserManager<User> users) : IUserService
{
    public Task<User?> GetByIdAsync(string id, CancellationToken cancellationToken = default) =>
        repository.GetByIdAsync(id, cancellationToken);

    public Task<PagedResult<User>> ListAsync(
        PagedQuery query,
        CancellationToken cancellationToken = default) =>
        repository.ListAsync(query, cancellationToken);

    public async Task<User> CreateAsync(
        string name,
        string email,
        CancellationToken cancellationToken = default)
    {
        var normalizedEmail = email.Trim().ToLowerInvariant();
        var user = new User
        {
            Name = name,
            Email = normalizedEmail,
            UserName = normalizedEmail,
            EmailConfirmed = true,
        };

        var result = await users.CreateAsync(user);

        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                string.Join("; ", result.Errors.Select(error => error.Description)));
        }

        return user;
    }

    public async Task<User?> UpdateAsync(
        string id,
        string name,
        string email,
        bool status,
        CancellationToken cancellationToken = default)
    {
        var user = await repository.GetByIdAsync(id, cancellationToken);

        if (user is null)
        {
            return null;
        }

        // Email is stored normalised so "Admin@X" and "admin@x" cannot both register.
        var normalizedEmail = email.Trim().ToLowerInvariant();

        user.Name = name;
        user.Status = status;
        user.Email = normalizedEmail;
        user.UserName = normalizedEmail;

        var result = await users.UpdateAsync(user);

        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                string.Join("; ", result.Errors.Select(error => error.Description)));
        }

        return user;
    }

    public async Task<bool> DeleteAsync(string id, CancellationToken cancellationToken = default)
    {
        var user = await repository.GetByIdAsync(id, cancellationToken);

        if (user is null)
        {
            return false;
        }

        await repository.DeleteAsync(user, cancellationToken);
        return true;
    }
}
