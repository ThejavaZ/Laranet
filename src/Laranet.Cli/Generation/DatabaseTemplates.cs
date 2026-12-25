namespace Laranet.Cli.Generation;

/// <summary>
/// Builds a self-contained EF Core context, design-time factory, configurations,
/// and an additive dependency-injection registration for one database.
/// </summary>
internal static class DatabaseTemplates
{
    public static string Context(
        GenerationContext context,
        string @namespace,
        string contextName,
        IReadOnlyList<string> entities,
        string configurationNamespace,
        string modelsNamespace)
    {
        var sets = entities.Count == 0
            ? string.Empty
            : string.Join(
                Environment.NewLine,
                entities.Select(entity =>
                    $"    public DbSet<{entity}> {CrudNames.PluralizeType(entity)} => Set<{entity}>();")) +
                "\n";

        var entityUsing = entities.Count == 0
            ? string.Empty
            : $"using {modelsNamespace};\n\n";

        return $$"""
            using Microsoft.EntityFrameworkCore;
            {{entityUsing}}namespace {{@namespace}};

            public sealed class {{contextName}} : DbContext
            {
                public {{contextName}}(DbContextOptions<{{contextName}}> options)
                    : base(options)
                {
                }

            {{sets}}
                protected override void OnModelCreating(ModelBuilder modelBuilder)
                {
                    base.OnModelCreating(modelBuilder);
                    // Only configurations in this context's namespace are applied, so
                    // additional contexts in the same project stay isolated.
                    modelBuilder.ApplyConfigurationsFromAssembly(
                        typeof({{contextName}}).Assembly,
                        type => type.Namespace == "{{configurationNamespace}}");
                }
            }

            """;
    }

    public static string Configuration(
        string @namespace,
        string entity,
        string modelsNamespace)
    {
        return $$"""
            using Microsoft.EntityFrameworkCore;
            using Microsoft.EntityFrameworkCore.Metadata.Builders;
            using {{modelsNamespace}};

            namespace {{@namespace}};

            public sealed class {{entity}}Configuration
                : IEntityTypeConfiguration<{{entity}}>
            {
                public void Configure(EntityTypeBuilder<{{entity}}> builder)
                {
                    builder.ToTable("{{CrudNames.PluralizeType(entity)}}");
                }
            }

            """;
    }

    public static string Factory(
        string @namespace,
        string contextNamespace,
        string contextName,
        DatabaseProvider provider,
        string connectionKey,
        bool usesPomeloMySql)
    {
        var usings = new List<string>
        {
            "using Microsoft.EntityFrameworkCore;",
            "using Microsoft.EntityFrameworkCore.Design;",
            "using Microsoft.Extensions.Configuration;",
            $"using {contextNamespace};",
        };

        if (usesPomeloMySql && provider is DatabaseProvider.MySql or DatabaseProvider.MariaDb)
        {
            usings.Add("using Pomelo.EntityFrameworkCore.MySql.Infrastructure;");
        }

        var call = ProviderCall(provider, usesPomeloMySql);

        return $$"""
            {{string.Join('\n', usings)}}

            namespace {{@namespace}};

            /// <summary>Design-time factory for {{contextName}}.</summary>
            public sealed class {{contextName}}Factory
                : IDesignTimeDbContextFactory<{{contextName}}>
            {
                public {{contextName}} CreateDbContext(string[] args)
                {
                    var connectionString = Environment.GetEnvironmentVariable(
                        "ConnectionStrings__{{connectionKey}}")
                        ?? new ConfigurationBuilder()
                            .SetBasePath(Directory.GetCurrentDirectory())
                            .AddJsonFile("appsettings.json", optional: true)
                            .AddJsonFile("appsettings.Development.json", optional: true)
                            .AddUserSecrets(typeof({{contextName}}).Assembly, optional: true)
                            .AddEnvironmentVariables()
                            .Build()
                            .GetConnectionString("{{connectionKey}}")
                        ?? throw new InvalidOperationException(
                            "No connection string '{{connectionKey}}' found. Set " +
                            "ConnectionStrings__{{connectionKey}} or use 'dotnet user-secrets set " +
                            "\"ConnectionStrings:{{connectionKey}}\" \"<value>\"'.");

                    var optionsBuilder = new DbContextOptionsBuilder<{{contextName}}>();
                    optionsBuilder.{{call}};

                    return new {{contextName}}(optionsBuilder.Options);
                }
            }

            """;
    }

    public static string Registration(
        string @namespace,
        string contextNamespace,
        string contextName,
        string shortName,
        string connectionKey,
        DatabaseProvider provider,
        bool usesLaranetConventions,
        bool usesPomeloMySql)
    {
        var usings = new List<string>
        {
            $"using {contextNamespace};",
            "using Microsoft.EntityFrameworkCore;",
        };

        if (usesLaranetConventions)
        {
            usings.Add("using Laranet.EntityFrameworkCore.Extensions;");
        }

        var call = ProviderCall(provider, usesPomeloMySql);
        var conventions = usesLaranetConventions
            ? "\n            .AddLaranetAuditing()\n            .AddLaranetSoftDelete()"
            : string.Empty;

        return $$"""
            {{string.Join('\n', usings)}}

            namespace {{@namespace}};

            /// <summary>
            /// Registers <see cref="{{contextName}}"/> with its own connection string.
            /// Call <c>builder.Services.Add{{shortName}}DatabaseConfiguration(builder.Configuration)</c>
            /// once in Program.cs to enable this database.
            /// </summary>
            public static class {{shortName}}DatabaseConfig
            {
                /// <summary>
                /// Adds {{contextName}} to the service collection using
                /// <c>ConnectionStrings:{{connectionKey}}</c>.
                /// </summary>
                public static IServiceCollection Add{{shortName}}DatabaseConfiguration(
                    this IServiceCollection services,
                    IConfiguration configuration)
                {
                    var connectionString = configuration.GetConnectionString("{{connectionKey}}")
                        ?? throw new InvalidOperationException(
                            "No connection string '{{connectionKey}}' found. Set " +
                            "ConnectionStrings__{{connectionKey}} or use 'dotnet user-secrets set " +
                            "\"ConnectionStrings:{{connectionKey}}\" \"<value>\"'.");

                    services.AddDbContext<{{contextName}}>(options => options
                        .{{call}}{{conventions}});

                    return services;
                }
            }

            """;
    }

    private static string ProviderCall(DatabaseProvider provider, bool usesPomeloMySql)
    {
        return provider switch
        {
            DatabaseProvider.Sqlite => "UseSqlite(connectionString)",
            DatabaseProvider.SqlServer => "UseSqlServer(connectionString)",
            DatabaseProvider.Postgres => "UseNpgsql(connectionString)",
            DatabaseProvider.MySql or DatabaseProvider.MariaDb => usesPomeloMySql
                ? "UseMySql(connectionString, ServerVersion.AutoDetect(connectionString))"
                : "UseMySQL(connectionString)",
            _ => throw new ArgumentOutOfRangeException(nameof(provider), provider, null),
        };
    }
}
