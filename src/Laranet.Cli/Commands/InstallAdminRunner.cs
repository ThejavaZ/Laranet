using System.CommandLine;
using Laranet.Cli.Generation;

namespace Laranet.Cli.Commands;

/// <summary>
/// Executes <c>laranet install:admin</c> idempotently.
/// </summary>
internal static class InstallAdminRunner
{
    private static readonly string[] AdminPackages =
    [
        "Laranet.Admin",
        "Laranet.Admin.AspNetCore",
        "Laranet.Admin.EntityFrameworkCore",
    ];

    public static int Run(
        ParseResult parseResult,
        Option<string> outputOption,
        Option<string?> namespaceOption,
        Option<bool> forceOption,
        Option<bool> dryRunOption,
        Option<bool> standaloneAuthOption,
        TextWriter output,
        TextWriter error)
    {
        return CliGuard.Run(
            () => Execute(
                parseResult,
                outputOption,
                namespaceOption,
                forceOption,
                dryRunOption,
                standaloneAuthOption,
                output,
                error),
            error);
    }

    private static int Execute(
        ParseResult parseResult,
        Option<string> outputOption,
        Option<string?> namespaceOption,
        Option<bool> forceOption,
        Option<bool> dryRunOption,
        Option<bool> standaloneAuthOption,
        TextWriter output,
        TextWriter error)
    {
        var outputDirectory = Path.GetFullPath(parseResult.GetValue(outputOption) ?? ".");
        var projectFile = ProjectResolver.Resolve(outputDirectory);
        var projectContent = File.ReadAllText(projectFile);

        ValidateProject(projectContent, projectFile);

        var baseNamespace = NamespaceResolver.Resolve(
            outputDirectory,
            parseResult.GetValue(namespaceOption));
        var contextName = ProjectContextResolver.ResolveContextName(
            Path.GetDirectoryName(projectFile)!);
        var force = parseResult.GetValue(forceOption);
        var dryRun = parseResult.GetValue(dryRunOption);
        var standaloneAuth = parseResult.GetValue(standaloneAuthOption);
        var version = LaranetVersion.Current;
        var hasPermissions = projectContent.Contains("Laranet.Permission", StringComparison.Ordinal);

        var files = new List<GeneratedFile>
        {
            new(
                Path.Combine(outputDirectory, "Config", "AdminConfig.cs"),
                BuildConfig(baseNamespace, contextName, standaloneAuth)),
            new(
                Path.Combine(outputDirectory, "Routes", "Admin.cs"),
                $$"""
                    namespace {{baseNamespace}}.Routes;

                    /// <summary>
                    /// Maps the experimental Laranet Admin Razor Pages.
                    /// Call <c>app.MapAdminRoutes();</c> once in Program.cs.
                    /// </summary>
                    public static class Admin
                    {
                        /// <summary>Maps Razor Pages used by the admin panel.</summary>
                        public static IEndpointRouteBuilder MapAdminRoutes(
                            this IEndpointRouteBuilder endpoints)
                        {
                            endpoints.MapRazorPages();

                            return endpoints;
                        }
                    }
                    """),
            new(
                Path.Combine(outputDirectory, "Admin", "README.md"),
                BuildDocumentation(version, hasPermissions, standaloneAuth)),
        };

        if (standaloneAuth)
        {
            files.Add(new GeneratedFile(
                Path.Combine(outputDirectory, "Database", "Factories", "AdminAuthenticationDbContextFactory.cs"),
                $$"""
                    using System.Reflection;
                    using Laranet.Admin.EntityFrameworkCore;
                    using Microsoft.EntityFrameworkCore;
                    using Microsoft.EntityFrameworkCore.Design;
                    using Microsoft.Extensions.Configuration;

                    namespace {{baseNamespace}}.Database.Factories;

                    /// <summary>
                    /// Design-time factory for standalone Admin authentication migrations.
                    /// </summary>
                    public sealed class AdminAuthenticationDbContextFactory
                        : IDesignTimeDbContextFactory<AdminAuthenticationDbContext>
                    {
                        public AdminAuthenticationDbContext CreateDbContext(string[] args)
                        {
                            var connectionString = new ConfigurationBuilder()
                                .SetBasePath(Directory.GetCurrentDirectory())
                                .AddJsonFile("appsettings.json", optional: true)
                                .AddJsonFile("appsettings.Development.json", optional: true)
                                .AddUserSecrets(Assembly.GetExecutingAssembly(), optional: true)
                                .AddEnvironmentVariables()
                                .Build()
                                .GetConnectionString("AdminAuth")
                                ?? throw new InvalidOperationException(
                                    "No connection string 'AdminAuth' found. Set " +
                                    "ConnectionStrings__AdminAuth or use user-secrets.");

                            var options = new DbContextOptionsBuilder<AdminAuthenticationDbContext>()
                                .UseSqlite(connectionString)
                                .Options;

                            return new AdminAuthenticationDbContext(options);
                        }
                    }
                    """));
        }

        var writer = new GenerationWriter(output, error, outputDirectory);
        var result = writer.Write(
            new GenerationPlan("Admin", files),
            new GenerationOptions(force, dryRun));

        if (result != 0)
        {
            return result;
        }

        foreach (var package in AdminPackages)
        {
            if (dryRun)
            {
                if (!PackageInstaller.HasPackage(outputDirectory, package))
                {
                    output.WriteLine($"would add      PackageReference {package} {version}");
                }

                continue;
            }

            if (PackageInstaller.EnsurePackage(outputDirectory, package, version) is { } added)
            {
                output.WriteLine($"added          PackageReference {added} {version}");
            }
        }

        if (dryRun)
        {
            return 0;
        }

        CliStyle.WriteSuccess(output, "Admin panel installed.");
        CliStyle.WriteNextStep(
            output,
            "Add builder.Services.AddAdminConfiguration(builder.Configuration); and " +
            "app.MapAdminRoutes(); to Program.cs, then run `laranet admin:resource <Entity>`.");

        if (standaloneAuth)
        {
            CliStyle.WriteWarning(
                output,
                "Standalone auth requires ConnectionStrings:AdminAuth and " +
                "`dotnet ef migrations add AddAdminAuth --context AdminAuthenticationDbContext`.");
        }

        return 0;
    }

    private static string BuildConfig(
        string baseNamespace,
        string contextName,
        bool standaloneAuth)
    {
        var usings = standaloneAuth
            ? "using Laranet.Admin.EntityFrameworkCore;\nusing Microsoft.EntityFrameworkCore;\n"
            : string.Empty;

        var standalone = standaloneAuth
            ? """
                            services.AddDbContext<AdminAuthenticationDbContext>(options =>
                                options.UseSqlite(
                                    configuration.GetConnectionString("AdminAuth")
                                    ?? throw new InvalidOperationException(
                                        "ConnectionStrings:AdminAuth is missing. Set it with " +
                                        "'dotnet user-secrets set \"ConnectionStrings:AdminAuth\" \"<value>\"'.")));
                            services.AddLaranetAdminAuthentication();
                            services.AddLaranetAdminEntityFrameworkCoreAuthentication();

                """
            : string.Empty;

        return $$"""
            using {{baseNamespace}}.DbContexts;
            using Laranet.Admin;
            using Laranet.Admin.AspNetCore;
            {{usings}}
            namespace {{baseNamespace}}.Config;

            /// <summary>
            /// Registers the experimental Laranet Admin panel with the EF Core adapter.
            /// Call <c>builder.Services.AddAdminConfiguration(builder.Configuration);</c>
            /// and <c>app.MapAdminRoutes();</c> once in Program.cs.
            /// </summary>
            public static class AdminConfig
            {
                /// <summary>Adds Admin services, Razor Pages, and the EF Core data adapter.</summary>
                public static IServiceCollection AddAdminConfiguration(
                    this IServiceCollection services,
                    IConfiguration configuration)
                {
                    services.AddLaranetAdmin(options => options.UseEfCore<{{contextName}}>());
                {{standalone}}                services.AddRazorPages();

                    return services;
                }
            }
            """;
    }

    private static string BuildDocumentation(
        string version,
        bool hasPermissions,
        bool standaloneAuth)
    {
        var precedenceNote = hasPermissions
            ? """

              ## Authorization policy provider precedence

              This project also references `Laranet.Permission`. Both integrations register
              `IAuthorizationPolicyProvider` with add-if-absent semantics: register
              `AddPermissionConfiguration()` **before** `AddAdminConfiguration()` if you
              want permission-name policies to take precedence, or register explicit
              policies in `AuthorizationOptions` (explicit policies win in both providers).
              Run `laranet doctor` to detect conflicts.

              """
            : string.Empty;

        var authNote = standaloneAuth
            ? """

              ## Standalone Admin authentication

              `AdminAuthenticationDbContext` and its design-time factory were generated.
              Set `ConnectionStrings:AdminAuth` (user-secrets or environment variable) and
              create the tables with:

              ```bash
              dotnet ef migrations add AddAdminAuth --context AdminAuthenticationDbContext
              dotnet ef database update --context AdminAuthenticationDbContext
              ```

              Do not use the in-memory user store in production.

              """
            : """

              ## Authentication

              The admin panel uses your existing ASP.NET Core authentication scheme.
              To enable the experimental standalone admin login instead, re-run
              `laranet install:admin --standalone-auth`.

              """;

        return $$"""
            # Laranet Admin

            `install:admin` added the three experimental Admin packages ({{version}}),
            `Config/AdminConfig.cs`, `Routes/Admin.cs`, and this guide.

            ## Next steps

            1. Add `builder.Services.AddAdminConfiguration(builder.Configuration);` to Program.cs.
            2. Add `app.MapAdminRoutes();` to Program.cs (before `app.Run();`).
            3. Create a resource: `laranet admin:resource <Entity>`.
            4. Verify the installation: `laranet admin:check`.
            5. Run the app and visit `/admin/<ResourceName>`.

            Admin is experimental and outside the 1.0 compatibility promise.
            {{precedenceNote}}{{authNote}}
            """;
    }

    private static void ValidateProject(string projectContent, string projectFile)
    {
        if (!projectContent.Contains("net10.0", StringComparison.Ordinal))
        {
            throw new CliException(
                $"'{projectFile}' does not target net10.0. " +
                "install:admin requires a .NET 10 project.");
        }
    }
}
