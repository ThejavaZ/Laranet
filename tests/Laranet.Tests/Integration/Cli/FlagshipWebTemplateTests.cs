using Laranet.Cli;
using Laranet.Tests.TestSupport;

namespace Laranet.Tests.Integration.Cli;

public class FlagshipWebTemplateTests
{
    [Fact]
    public void New_ShouldGenerateTailwindWebRootStorageAndCompose()
    {
        using var directory = new TemporaryDirectory();

        var result = Run(
            "new",
            "shop-api",
            "--output",
            directory.Root);

        Assert.Equal(0, result.ExitCode);

        var project = directory.GetPath("shop-api");

        foreach (var relativePath in new[]
        {
            "Styles/app.css",
            "scripts/tailwind.sh",
            "scripts/tailwind.ps1",
            "wwwroot/favicon.svg",
            "Storage/.gitkeep",
            "AGENTS.md",
            "docker-compose.yml",
            ".env",
            ".env.example",
        })
        {
            Assert.True(File.Exists(Path.Combine(project, relativePath)), relativePath);
        }

        Assert.False(Directory.Exists(Path.Combine(project, "Public")));

        var projectFile = File.ReadAllText(Path.Combine(project, "shop-api.csproj"));
        Assert.Contains("LaranetTailwindCss", projectFile);
        Assert.Contains("v4.3.5", projectFile);
        Assert.Contains("Styles/app.css", projectFile);

        var welcome = File.ReadAllText(
            Path.Combine(project, "Views", "Home", "Welcome.cshtml"));
        Assert.Contains("/css/app.css", welcome);
        Assert.Contains("bg-gradient-to-br", welcome);
        Assert.Contains("max-w-2xl", welcome);
        Assert.DoesNotContain("<style>", welcome);
        Assert.DoesNotContain("cdn.tailwindcss.com", welcome);

        var uploadConfig = File.ReadAllText(
            Path.Combine(project, "Config", "UploadConfig.cs"));
        Assert.Contains("Storage", uploadConfig);
        Assert.Contains("ResolveUploadsPath", uploadConfig);

        var gitIgnore = File.ReadAllText(Path.Combine(project, ".gitignore"));
        Assert.Contains(".env", gitIgnore);
        Assert.Contains("!.env.example", gitIgnore);
        Assert.Contains("Storage/*", gitIgnore);
        Assert.Contains("!Storage/.gitkeep", gitIgnore);
        Assert.Contains("wwwroot/css/app.css", gitIgnore);

        var compose = File.ReadAllText(Path.Combine(project, "docker-compose.yml"));
        Assert.Contains("profiles: [\"full\"]", compose);
        Assert.Contains("profiles: [\"cache\"]", compose);
        Assert.Contains("axllent/mailpit:", compose);
        Assert.Contains("condition: service_healthy", compose);
        Assert.DoesNotContain("{{", compose);
    }

    [Fact]
    public void New_ShouldNotStartTheApplicationByDefaultInCompose()
    {
        using var directory = new TemporaryDirectory();

        Run("new", "shop-api", "--output", directory.Root);

        var compose = File.ReadAllText(
            Path.Combine(directory.GetPath("shop-api"), "docker-compose.yml"));

        var appSection = compose[
            compose.IndexOf("  app:", StringComparison.Ordinal)..];

        Assert.Contains("profiles: [\"full\"]", appSection);
        Assert.DoesNotContain("db:", compose);
    }

    [Theory]
    [InlineData("sqlserver", "mcr.microsoft.com/mssql/server")]
    [InlineData("postgres", "postgres:")]
    [InlineData("mysql", "mysql:")]
    [InlineData("mariadb", "mariadb:")]
    public void New_ShouldGenerateProviderDatabaseServiceAndDevSecrets(
        string database,
        string expectedImage)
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
        var compose = File.ReadAllText(Path.Combine(project, "docker-compose.yml"));

        Assert.Contains($"image: {expectedImage}", compose);
        Assert.Contains("  db:", compose);
        Assert.Contains("healthcheck:", compose);
        Assert.Contains("volumes:", compose);
        Assert.Contains("      db:\n        condition: service_healthy", compose);
        Assert.DoesNotContain("{{", compose);

        var env = File.ReadAllText(Path.Combine(project, ".env"));
        var example = File.ReadAllText(Path.Combine(project, ".env.example"));

        Assert.Contains("DB_HOST=localhost", env);
        Assert.Contains("Auth__Secret=", env);
        Assert.DoesNotContain("<at least 32 random characters>", env);
        Assert.Contains("<at least 32 random characters>", example);
        Assert.DoesNotContain("{{", env);
        Assert.DoesNotContain("{{", example);
    }

    [Fact]
    public void New_ShouldWirePagedResultFromLaranetDataInTheExampleUserListing()
    {
        using var directory = new TemporaryDirectory();

        Run("new", "shop-api", "--output", directory.Root);

        var project = directory.GetPath("shop-api");

        var query = File.ReadAllText(Path.Combine(project, "Common", "PagedQuery.cs"));
        Assert.Contains("[Range(1, MaxPageSize)]", query);
        Assert.Contains("SortBy", query);

        var repository = File.ReadAllText(
            Path.Combine(project, "App", "Http", "Repository", "UserRepository.cs"));
        Assert.Contains(".Search(", repository);
        Assert.Contains(".OrderBy(", repository);
        Assert.Contains(".PaginateAsync(", repository);
        Assert.Contains("Laranet.Data.Pagination", repository);

        var controller = File.ReadAllText(
            Path.Combine(project, "App", "Http", "Controllers", "UserController.cs"));
        Assert.Contains("[FromQuery] PagedQuery query", controller);
        Assert.Contains("WritePaginationHeaders(Response)", controller);
        Assert.Contains("PagedResult<UserResource>", controller);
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
