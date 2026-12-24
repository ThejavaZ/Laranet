using System.Security.Cryptography;

namespace Laranet.Cli.Generation;

/// <summary>
/// Builds the provider-specific parts of the flagship Docker Compose stack and its
/// <c>.env</c> files from a single source of truth.
/// </summary>
internal static class LaranetCompose
{
    /// <summary>
    /// Values rendered into the compose, <c>.env</c>, and <c>.env.example</c> templates.
    /// </summary>
    internal sealed record Values(
        string DatabaseService,
        string DatabaseVolumes,
        string DatabaseDependsOn,
        string AppDatabaseEnvironment,
        string EnvDatabaseVariables,
        string LocalConnectionString,
        string DefaultDependencies,
        string DbHostNote,
        string AuthSecret,
        string AdminPassword);

    /// <summary>
    /// Creates the values for a database provider.
    /// </summary>
    /// <param name="database">The selected database provider.</param>
    /// <param name="projectName">The generated project name, used as the database name.</param>
    /// <param name="generateSecrets">
    /// Whether to generate development secrets (<c>.env</c>) instead of placeholders
    /// (<c>.env.example</c>).
    /// </param>
    /// <returns>The values to render.</returns>
    public static Values Create(
        DatabaseProvider database,
        string projectName,
        bool generateSecrets)
    {
        var secret = generateSecrets ? NewSecret(48) : "<at least 32 random characters>";
        var adminPassword = generateSecrets
            ? $"Aa1!{NewSecret(20)}"
            : "<development administrator password>";

        var (service, volumes, dependsOn, appEnvironment, envVariables, localConnection) =
            database switch
            {
                DatabaseProvider.Sqlite => (
                    "  # SQLite is a local file (Database/" + projectName + ".db); no database container is needed.",
                    string.Empty,
                    string.Empty,
                    string.Empty,
                    string.Empty,
                    $"Data Source=Database/{projectName}.db"),
                DatabaseProvider.SqlServer => SqlServer(projectName, generateSecrets),
                DatabaseProvider.Postgres => Postgres(projectName, generateSecrets),
                DatabaseProvider.MySql => MySql(projectName, generateSecrets, "mysql"),
                DatabaseProvider.MariaDb => MySql(projectName, generateSecrets, "mariadb"),
                _ => throw new ArgumentOutOfRangeException(nameof(database), database, null),
            };

        var defaultDependencies = database == DatabaseProvider.Sqlite
            ? "Mailpit"
            : "the database and Mailpit";
        var dbHostNote = database == DatabaseProvider.Sqlite
            ? "# SQLite is a local file (Database/" + projectName + ".db); no DB_HOST override is needed."
            : "# DB_HOST=localhost is for the app running on the host. Inside the app container,\n" +
              "# the compose file overrides DB_HOST with the compose service name (\"db\").";

        return new Values(
            service,
            volumes,
            dependsOn,
            appEnvironment,
            envVariables,
            localConnection,
            defaultDependencies,
            dbHostNote,
            secret,
            adminPassword);
    }

    private static (
        string Service,
        string Volumes,
        string DependsOn,
        string AppEnvironment,
        string EnvVariables,
        string LocalConnection) SqlServer(string projectName, bool generateSecrets)
    {
        var password = generateSecrets ? $"Aa1!{NewSecret(24)}" : "<development SA password>";

        return (
            """
              db:
                image: mcr.microsoft.com/mssql/server:2022-latest
                restart: unless-stopped
                environment:
                  ACCEPT_EULA: "Y"
                  MSSQL_SA_PASSWORD: ${DB_SA_PASSWORD}
                ports:
                  - "1433:1433"
                volumes:
                  - sqlserver-data:/var/opt/mssql
                healthcheck:
                  test: ["CMD-SHELL", "/opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P \"$$MSSQL_SA_PASSWORD\" -C -Q \"SELECT 1\""]
                  interval: 10s
                  timeout: 5s
                  retries: 10
                  start_period: 20s
            """,
            "  sqlserver-data:\n",
            "      db:\n        condition: service_healthy\n",
            $"      ConnectionStrings__DefaultConnection: \"Server=db;Database={projectName};User Id=sa;Password=${{DB_SA_PASSWORD}};TrustServerCertificate=True\"\n",
            $"DB_SA_PASSWORD={password}\n",
            $"Server=localhost;Database={projectName};User Id=sa;Password={password};TrustServerCertificate=True");
    }

    private static (
        string Service,
        string Volumes,
        string DependsOn,
        string AppEnvironment,
        string EnvVariables,
        string LocalConnection) Postgres(string projectName, bool generateSecrets)
    {
        var password = generateSecrets ? NewSecret(24) : "<development database password>";

        return (
            """
              db:
                image: postgres:17-alpine
                restart: unless-stopped
                environment:
                  POSTGRES_DB: ${DB_NAME}
                  POSTGRES_USER: ${DB_USER}
                  POSTGRES_PASSWORD: ${DB_PASSWORD}
                ports:
                  - "5432:5432"
                volumes:
                  - postgres-data:/var/lib/postgresql/data
                healthcheck:
                  test: ["CMD-SHELL", "pg_isready -U \"$$POSTGRES_USER\" -d \"$$POSTGRES_DB\""]
                  interval: 5s
                  timeout: 3s
                  retries: 10
            """,
            "  postgres-data:\n",
            "      db:\n        condition: service_healthy\n",
            $"      ConnectionStrings__DefaultConnection: \"Host=db;Database={projectName};Username=${{DB_USER}};Password=${{DB_PASSWORD}}\"\n",
            $"DB_NAME={projectName}\nDB_USER=postgres\nDB_PASSWORD={password}\n",
            $"Host=localhost;Database={projectName};Username=postgres;Password={password}");
    }

    private static (
        string Service,
        string Volumes,
        string DependsOn,
        string AppEnvironment,
        string EnvVariables,
        string LocalConnection) MySql(
            string projectName,
            bool generateSecrets,
            string flavor)
    {
        var password = generateSecrets ? $"Aa1!{NewSecret(24)}" : "<development database password>";
        var isMariaDb = flavor == "mariadb";
        var image = isMariaDb ? "mariadb:11.4" : "mysql:8.4";
        var databaseVariable = isMariaDb ? "MARIADB_DATABASE" : "MYSQL_DATABASE";
        var userVariable = isMariaDb ? "MARIADB_USER" : "MYSQL_USER";
        var passwordVariable = isMariaDb ? "MARIADB_PASSWORD" : "MYSQL_PASSWORD";
        var rootPasswordVariable = isMariaDb ? "MARIADB_ROOT_PASSWORD" : "MYSQL_ROOT_PASSWORD";
        var healthcheck = isMariaDb
            ? """
                healthcheck:
                  test: ["CMD", "healthcheck.sh", "--connect", "--innodb_initialized"]
                  interval: 5s
                  timeout: 3s
                  retries: 10
            """
            : """
                healthcheck:
                  test: ["CMD-SHELL", "mysqladmin ping -h 127.0.0.1 -u root -p\"$$MYSQL_ROOT_PASSWORD\""]
                  interval: 5s
                  timeout: 3s
                  retries: 10
            """;

        return (
            $$"""
              db:
                image: {{image}}
                restart: unless-stopped
                environment:
                  {{databaseVariable}}: ${DB_NAME}
                  {{userVariable}}: ${DB_USER}
                  {{passwordVariable}}: ${DB_PASSWORD}
                  {{rootPasswordVariable}}: ${DB_ROOT_PASSWORD}
                ports:
                  - "3307:3306"
                volumes:
                  - {{flavor}}-data:/var/lib/mysql
            {{healthcheck}}
            """,
            $"  {flavor}-data:\n",
            "      db:\n        condition: service_healthy\n",
            $"      ConnectionStrings__DefaultConnection: \"Server=db;Port=3306;Database={projectName};User Id=${{DB_USER}};Password=${{DB_PASSWORD}}\"\n",
            $"DB_NAME={projectName}\nDB_USER=app\nDB_PASSWORD={password}\nDB_ROOT_PASSWORD={password}\n",
            $"Server=localhost;Port=3307;Database={projectName};User Id=app;Password={password}");
    }

    private static string NewSecret(int byteCount)
    {
        return Convert.ToHexString(RandomNumberGenerator.GetBytes(byteCount))
            .ToLowerInvariant();
    }
}
