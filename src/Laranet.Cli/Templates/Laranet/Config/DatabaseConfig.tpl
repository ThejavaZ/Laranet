using {{RootNamespace}}.DbContexts;
using Laranet.EntityFrameworkCore.Extensions;
using Microsoft.EntityFrameworkCore;

namespace {{RootNamespace}}.Config;

/// <summary>
/// DbContext registration, including the Laranet conventions that
/// <c>Common/Entity</c> depends on.
/// </summary>
public static class DatabaseConfiguration
{
    /// <summary>
    /// Registers <see cref="AppDbContext"/> with the connection string and the opt-in
    /// auditing and soft-delete conventions.
    /// </summary>
    /// <remarks>
    /// Without the two <c>AddLaranet*</c> calls, entities implementing
    /// <c>IAuditable</c> and <c>ISoftDeletable</c> compile but their timestamps and
    /// soft-delete flag are never maintained.
    /// </remarks>
    public static IServiceCollection AddDatabaseConfiguration(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "No connection string found. Set ConnectionStrings__DefaultConnection or " +
                "run 'dotnet user-secrets set \"ConnectionStrings:DefaultConnection\" \"<value>\"'.");
        }

        services.AddDbContext<AppDbContext>(options =>
            options.UseSqlServer(
                connectionString,
                sql => sql.EnableRetryOnFailure())
                .AddLaranetAuditing()
                .AddLaranetSoftDelete());

        return services;
    }
}
