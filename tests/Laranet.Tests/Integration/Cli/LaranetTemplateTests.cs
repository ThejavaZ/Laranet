using Laranet.Cli;
using Laranet.Cli.Generation;
using Laranet.Tests.TestSupport;

namespace Laranet.Tests.Integration.Cli;

public class LaranetTemplateTests
{
    [Fact]
    public void New_ShouldGenerateFrameworkFiles_WithDefaultTemplate()
    {
        using var directory = new TemporaryDirectory();

        var result = Run(
            "new",
            "shop-api",
            "--namespace",
            "Contoso.Shop",
            "--output",
            directory.Root);

        Assert.Equal(0, result.ExitCode);

        var project = directory.GetPath("shop-api");

        foreach (var relativePath in new[]
        {
            "Config/DatabaseConfig.cs",
            "Config/AuthenticationConfig.cs",
            "Config/JwtTokenService.cs",
            "Config/CorsConfig.cs",
            "Config/RateLimitConfig.cs",
            "Config/OpenApiConfig.cs",
            "Config/UploadConfig.cs",
            "Config/ServicesConfig.cs",
            "Config/MiddlewareConfig.cs",
            "Config/ValidationConfig.cs",
            "Common/Entity.cs",
            "Routes/Api.cs",
            "Routes/Web.cs",
            "App/Middleware/ErrorHandlingMiddleware.cs",
            "App/Models/User.cs",
            "App/Http/Controllers/AuthController.cs",
            "Database/DbContexts/AppDbContext.cs",
            "Database/Configurations/UserConfiguration.cs",
            "Database/Factories/AppDbContextFactory.cs",
            "Database/Seeders/AdminSeeder.cs",
            "appsettings.json",
            "appsettings.Development.json",
            "Properties/launchSettings.json",
            "global.json",
            ".config/dotnet-tools.json",
            "Dockerfile",
            ".dockerignore",
            ".github/workflows/ci.yml",
            "README.md",
        })
        {
            Assert.True(File.Exists(Path.Combine(project, relativePath)), relativePath);
        }

        Assert.Contains(
            "namespace Contoso.Shop.Config;",
            File.ReadAllText(Path.Combine(project, "Config", "DatabaseConfig.cs")));
        Assert.Contains(
            "namespace Contoso.Shop.DbContexts;",
            File.ReadAllText(Path.Combine(project, "Database", "DbContexts", "AppDbContext.cs")));
        Assert.Contains(
            "ENTRYPOINT [\"dotnet\", \"shop-api.dll\"]",
            File.ReadAllText(Path.Combine(project, "Dockerfile")));
    }

    [Fact]
    public void New_ShouldUseOneIdentityUserTable()
    {
        using var directory = new TemporaryDirectory();

        Run("new", "shop-api", "--output", directory.Root);

        var project = directory.GetPath("shop-api");
        var user = File.ReadAllText(Path.Combine(project, "App", "Models", "User.cs"));
        var context = File.ReadAllText(
            Path.Combine(project, "Database", "DbContexts", "AppDbContext.cs"));

        Assert.Contains("public class User : IdentityUser, IAuditable, ISoftDeletable", user);
        Assert.Contains(
            "IdentityDbContext<User, IdentityRole, string>",
            context);
        Assert.DoesNotContain("ToTable(\"AppUsers\")", context);
        Assert.DoesNotContain("AppUsers", context);
    }

    [Fact]
    public void New_ShouldFilterUniqueIndexesForSoftDeletedUsers()
    {
        using var directory = new TemporaryDirectory();

        Run("new", "shop-api", "--database", "sqlserver", "--output", directory.Root);

        var project = directory.GetPath("shop-api");
        var configuration = File.ReadAllText(
            Path.Combine(project, "Database", "Configurations", "UserConfiguration.cs"));

        Assert.Contains("HasFilter(\"[IsDeleted] = 0\")", configuration);
        Assert.Contains("HasDatabaseName(\"UserNameIndex\")", configuration);

        var migration = File.ReadAllText(
            Directory.GetFiles(
                Path.Combine(project, "Database", "Migrations"),
                "*_InitialCreate.cs").Single());

        Assert.Contains("name: \"AspNetUsers\"", migration);
        Assert.Contains("filter: \"[IsDeleted] = 0\"", migration);
    }

    [Fact]
    public void New_ShouldMarkDomainStubsAndLeaveNoUnresolvedTokens()
    {
        using var directory = new TemporaryDirectory();

        Run("new", "shop-api", "--output", directory.Root);

        var project = directory.GetPath("shop-api");

        Assert.Contains(
            "STUB — replace",
            File.ReadAllText(Path.Combine(project, "App", "Models", "User.cs")));
        Assert.Contains(
            "STUB — replace",
            File.ReadAllText(Path.Combine(project, "App", "Http", "Controllers", "UserController.cs")));

        foreach (var file in Directory.EnumerateFiles(project, "*", SearchOption.AllDirectories))
        {
            if (Path.GetFileName(file).EndsWith(".json", StringComparison.OrdinalIgnoreCase) ||
                Path.GetFileName(file).EndsWith(".cs", StringComparison.OrdinalIgnoreCase) ||
                Path.GetFileName(file).EndsWith(".cshtml", StringComparison.OrdinalIgnoreCase) ||
                Path.GetFileName(file).EndsWith(".md", StringComparison.OrdinalIgnoreCase))
            {
                var content = File.ReadAllText(file);

                Assert.DoesNotContain("{{", content);
                Assert.DoesNotContain("}}", content);
            }
        }

        Assert.DoesNotContain(
            "Warehouse",
            File.ReadAllText(Path.Combine(project, "appsettings.json")));
    }

    [Fact]
    public void New_ShouldAddFrameworkAndRequestedPackages()
    {
        using var directory = new TemporaryDirectory();

        var result = Run(
            "new",
            "shop-api",
            "--with",
            "http",
            "--output",
            directory.Root);

        Assert.Equal(0, result.ExitCode);

        var project = File.ReadAllText(directory.GetPath("shop-api", "shop-api.csproj"));

        Assert.Contains("<UserSecretsId>", project);
        Assert.Contains("Include=\"Microsoft.EntityFrameworkCore.Sqlite\" Version=\"10.0.16\"", project);
        Assert.Contains("<PrivateAssets>all</PrivateAssets>", project);

        foreach (var package in PackageCatalog.All.Where(package => package != "Laranet.Mail"))
        {
            var reference = $"Include=\"{package}\"";
            var count = project.Split(reference, StringSplitOptions.None).Length - 1;

            Assert.True(count == 1, $"Expected one reference for {package}, found {count}.");
        }

        Assert.DoesNotContain("Include=\"Laranet.Mail\"", project);
    }

    [Fact]
    public void New_ShouldGenerateWelcomePageAndWebRoutes()
    {
        using var directory = new TemporaryDirectory();

        var result = Run("new", "shop-api", "--output", directory.Root);

        Assert.Equal(0, result.ExitCode);

        var project = directory.GetPath("shop-api");
        var welcome = File.ReadAllText(
            Path.Combine(project, "Views", "Home", "Welcome.cshtml"));
        var web = File.ReadAllText(Path.Combine(project, "Routes", "Web.cs"));
        var api = File.ReadAllText(Path.Combine(project, "Routes", "Api.cs"));
        var program = File.ReadAllText(Path.Combine(project, "Program.cs"));
        var home = File.ReadAllText(
            Path.Combine(project, "App", "Http", "Controllers", "HomeController.cs"));

        Assert.Contains("Laranet", welcome);
        Assert.Contains($"v{LaranetVersion.Current}", welcome);
        Assert.Contains("Health", welcome);
        Assert.Contains("OpenAPI", welcome);
        Assert.Contains("API reference", welcome);
        Assert.Contains("MapControllerRoute", web);
        Assert.Contains("MapControllers", api);
        Assert.Contains("AddControllersWithViews", program);
        Assert.Contains("app.MapGet(\"/status\"", program);
        Assert.DoesNotContain("app.MapGet(\"/\"", program);
        Assert.Contains("Task<IActionResult> Welcome(", home);
    }

    [Fact]
    public void New_ShouldUseSqliteByDefault()
    {
        using var directory = new TemporaryDirectory();

        Run("new", "shop-api", "--output", directory.Root);

        var project = directory.GetPath("shop-api");
        var settings = File.ReadAllText(Path.Combine(project, "appsettings.json"));
        var databaseConfig = File.ReadAllText(
            Path.Combine(project, "Config", "DatabaseConfig.cs"));
        var gitIgnore = File.ReadAllText(Path.Combine(project, ".gitignore"));

        Assert.Contains(
            "\"DefaultConnection\": \"Data Source=Database/shop-api.db\"",
            settings);
        Assert.Contains("UseSqlite(connectionString)", databaseConfig);
        Assert.Contains(
            "Directory.CreateDirectory(Path.Combine(environment.ContentRootPath, \"Database\"))",
            databaseConfig);
        Assert.Contains("Database/*.db*", gitIgnore);
    }

    [Theory]
    [InlineData("sqlite", "Microsoft.EntityFrameworkCore.Sqlite", "UseSqlite", "\\\"IsDeleted\\\" = 0")]
    [InlineData("sqlserver", "Microsoft.EntityFrameworkCore.SqlServer", "UseSqlServer", "[IsDeleted] = 0")]
    [InlineData("postgres", "Npgsql.EntityFrameworkCore.PostgreSQL", "UseNpgsql", "\\\"IsDeleted\\\" = false")]
    [InlineData("postgresql", "Npgsql.EntityFrameworkCore.PostgreSQL", "UseNpgsql", "\\\"IsDeleted\\\" = false")]
    [InlineData("psql", "Npgsql.EntityFrameworkCore.PostgreSQL", "UseNpgsql", "\\\"IsDeleted\\\" = false")]
    [InlineData("mysql", "MySql.EntityFrameworkCore", "UseMySQL", "HasIndex(\"ActiveEmail\")")]
    [InlineData("mariadb", "MySql.EntityFrameworkCore", "UseMySQL", "HasIndex(\"ActiveEmail\")")]
    public void New_ShouldSelectDatabaseProvider(
        string database,
        string expectedPackage,
        string expectedUseCall,
        string expectedFilter)
    {
        using var directory = new TemporaryDirectory();

        var result = Run(
            "new",
            "shop-api",
            "--database",
            database,
            "--output",
            directory.Root);

        Assert.Equal(0, result.ExitCode);

        var project = directory.GetPath("shop-api");
        var projectFile = File.ReadAllText(Path.Combine(project, "shop-api.csproj"));
        var databaseConfig = File.ReadAllText(
            Path.Combine(project, "Config", "DatabaseConfig.cs"));
        var configuration = File.ReadAllText(
            Path.Combine(project, "Database", "Configurations", "UserConfiguration.cs"));
        var settings = File.ReadAllText(Path.Combine(project, "appsettings.json"));
        var migration = File.ReadAllText(
            Directory.GetFiles(
                Path.Combine(project, "Database", "Migrations"),
                "*_InitialCreate.cs").Single());

        Assert.Contains($"Include=\"{expectedPackage}\"", projectFile);
        Assert.Contains($"{expectedUseCall}(connectionString", databaseConfig);
        Assert.Contains(expectedFilter, configuration);
        Assert.Contains("name: \"AspNetUsers\"", migration);

        if (database is "mysql" or "mariadb")
        {
            Assert.Contains("ActiveEmail", migration);
            Assert.DoesNotContain("computedColumnSql", migration);
        }
        else
        {
            Assert.Contains(expectedFilter, migration);
        }

        Assert.Equal(
            database == "mariadb",
            File.Exists(Path.Combine(project, "Database", "MariaDbHistoryRepository.cs")));
        Assert.Equal(
            database is "mysql" or "mariadb",
            File.Exists(Path.Combine(project, "Database", "UserActiveColumnsInterceptor.cs")));

        if (database == "sqlite")
        {
            Assert.Contains("Data Source=Database/shop-api.db", settings);
        }
        else
        {
            Assert.Contains("\"DefaultConnection\": \"\"", settings);
            Assert.DoesNotContain("Database/*.db*", File.ReadAllText(Path.Combine(project, ".gitignore")));
        }
    }

    [Fact]
    public void New_ShouldRejectUnknownDatabaseProvider()
    {
        using var directory = new TemporaryDirectory();

        var result = Run(
            "new",
            "shop-api",
            "--database",
            "oracle",
            "--output",
            directory.Root);

        Assert.NotEqual(0, result.ExitCode);
        Assert.Contains("not a known database provider", result.Error);
    }

    private static CommandResult Run(params string[] args)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();

        var exitCode = CliApplication.Execute(args, output, error);

        return new CommandResult(exitCode, output.ToString(), error.ToString());
    }

    private sealed record CommandResult(int ExitCode, string Output, string Error);
}
