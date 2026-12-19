using {{RootNamespace}}.Models;
using Microsoft.AspNetCore.Identity;

namespace {{RootNamespace}}.Database.Seeders;

/// <summary>
/// Creates the first administrator so a fresh database is usable without a manual
/// SQL insert.
/// </summary>
/// <remarks>
/// Idempotent: running it twice leaves the database unchanged. The password comes from
/// configuration and is never hard-coded, so a leaked repository cannot yield an
/// administrator account.
/// </remarks>
public sealed class AdminSeeder(
    UserManager<User> users,
    IConfiguration configuration,
    ILogger<AdminSeeder> logger)
{
    /// <summary>
    /// Ensures an administrator exists, creating one from configuration when missing.
    /// </summary>
    public async Task RunAsync(CancellationToken cancellationToken = default)
    {
        var email = configuration["Seed:AdminEmail"] ?? "admin@localhost";

        if (await users.FindByEmailAsync(email) is not null)
        {
            logger.LogDebug("Administrator {Email} already exists", email);
            return;
        }

        var password = configuration["Seed:AdminPassword"];

        if (string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException(
                "No administrator to seed. Set Seed:AdminPassword with " +
                "'dotnet user-secrets set \"Seed:AdminPassword\" \"<value>\"' or the " +
                "Seed__AdminPassword environment variable.");
        }

        var user = new User
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
        };

        var result = await users.CreateAsync(user, password);

        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                $"Could not seed the administrator: " +
                string.Join("; ", result.Errors.Select(error => error.Description)));
        }

        logger.LogInformation("Seeded administrator {Email}", email);
    }
}
