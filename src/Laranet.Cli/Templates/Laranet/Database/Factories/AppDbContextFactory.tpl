using System.Reflection;
using {{RootNamespace}}.DbContexts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace {{RootNamespace}}.Database.Factories;

/// <summary>
/// Design-time factory so <c>dotnet ef migrations</c> works without starting the app.
/// </summary>
/// <remarks>
/// The connection string is resolved the same way at runtime: environment variable
/// first, then the standard configuration sources (appsettings, user-secrets). Nothing
/// is hard-coded, so the factory works on any machine without editing this file.
/// </remarks>
public sealed class AppDbContextFactory
    : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var connectionString = ResolveConnectionString()
            ?? throw new InvalidOperationException(
                "No connection string found. Set ConnectionStrings__DefaultConnection " +
                "or run 'dotnet user-secrets set \"ConnectionStrings:DefaultConnection\" \"<value>\"'.");

        var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();

        optionsBuilder.UseSqlServer(
            connectionString,
            sql => sql.EnableRetryOnFailure());

        return new AppDbContext(optionsBuilder.Options);
    }

    private static string? ResolveConnectionString()
    {
        var fromEnvironment = Environment.GetEnvironmentVariable(
            "ConnectionStrings__DefaultConnection");

        if (!string.IsNullOrWhiteSpace(fromEnvironment))
        {
            return fromEnvironment;
        }

        var configuration = new ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.json", optional: true)
            .AddJsonFile("appsettings.Development.json", optional: true)
            .AddUserSecrets(Assembly.GetExecutingAssembly(), optional: true)
            .AddEnvironmentVariables()
            .Build();

        return configuration.GetConnectionString("DefaultConnection");
    }
}
