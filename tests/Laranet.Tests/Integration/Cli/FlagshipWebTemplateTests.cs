using Laranet.Cli;
using Laranet.Tests.TestSupport;

namespace Laranet.Tests.Integration.Cli;

public class FlagshipWebTemplateTests
{
    [Fact]
    public void New_ShouldGenerateVanillaCssWebRootStorageAndCompose()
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
            "wwwroot/css/app.css",
            "wwwroot/js/app.js",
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
        Assert.False(Directory.Exists(Path.Combine(project, "Styles")));
        Assert.False(Directory.Exists(Path.Combine(project, "scripts")));

        var projectFile = File.ReadAllText(Path.Combine(project, "shop-api.csproj"));
        Assert.DoesNotContain("Tailwind", projectFile, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("<Target ", projectFile, StringComparison.Ordinal);

        var welcome = File.ReadAllText(
            Path.Combine(project, "Views", "Home", "Welcome.cshtml"));
        Assert.Contains("class=\"hero\"", welcome);
        Assert.True(File.Exists(Path.Combine(project, "Views", "Shared", "_Brand.cshtml")));
        Assert.Contains("class=\"stat-grid\"", welcome);
        Assert.Contains("Components/_Button", welcome);
        Assert.DoesNotContain("<style>", welcome);
        Assert.DoesNotContain("tailwind", welcome, StringComparison.OrdinalIgnoreCase);

        var layout = File.ReadAllText(
            Path.Combine(project, "Views", "Shared", "_Layout.cshtml"));
        Assert.Contains("/css/app.css", layout);
        Assert.Contains("<script src=\"/js/app.js\" defer></script>", layout);
        Assert.Contains("_Topbar", layout);
        Assert.Contains("_Sidebar", layout);
        Assert.Contains("_Footer", layout);
        Assert.True(File.Exists(
            Path.Combine(project, "Views", "Shared", "_Toasts.cshtml")));
        Assert.Contains("Dashboard", File.ReadAllText(
            Path.Combine(project, "Views", "Shared", "_Sidebar.cshtml")));

        var script = File.ReadAllText(
            Path.Combine(project, "wwwroot", "js", "app.js"));
        Assert.Contains("DOMContentLoaded", script);
        Assert.DoesNotContain("import ", script);
        Assert.DoesNotContain("require(", script);

        var stylesheet = File.ReadAllText(
            Path.Combine(project, "wwwroot", "css", "app.css"));
        Assert.Contains(".card {", stylesheet);
        Assert.Contains(".status-grid {", stylesheet);
        Assert.Contains(".sidebar-link {", stylesheet);
        Assert.Contains("@media", stylesheet);
        Assert.DoesNotContain("@import \"tailwindcss\"", stylesheet);

        var readme = File.ReadAllText(Path.Combine(project, "README.md"));
        Assert.Contains("plain vanilla CSS", readme);
        Assert.DoesNotContain("tailwind", readme, StringComparison.OrdinalIgnoreCase);

        var agents = File.ReadAllText(Path.Combine(project, "AGENTS.md"));
        Assert.DoesNotContain("tailwind", agents, StringComparison.OrdinalIgnoreCase);

        var uploadConfig = File.ReadAllText(
            Path.Combine(project, "Config", "UploadConfig.cs"));
        Assert.Contains("Storage", uploadConfig);
        Assert.Contains("ResolveUploadsPath", uploadConfig);

        var gitIgnore = File.ReadAllText(Path.Combine(project, ".gitignore"));
        Assert.Contains(".env", gitIgnore);
        Assert.Contains("!.env.example", gitIgnore);
        Assert.Contains("Storage/*", gitIgnore);
        Assert.Contains("!Storage/.gitkeep", gitIgnore);
        Assert.DoesNotContain("wwwroot/css/app.css", gitIgnore);
        Assert.DoesNotContain(".laranet", gitIgnore);

        var compose = File.ReadAllText(Path.Combine(project, "docker-compose.yml"));
        Assert.Contains("profiles: [\"full\"]", compose);
        Assert.Contains("profiles: [\"cache\"]", compose);
        Assert.Contains("axllent/mailpit:", compose);
        Assert.Contains("condition: service_healthy", compose);
        Assert.DoesNotContain("{{", compose);
    }

    [Fact]
    public void New_ShouldGenerateVanillaCssForMvcWelcomePage()
    {
        using var directory = new TemporaryDirectory();

        var result = Run(
            "new",
            "shop-mvc",
            "--template",
            "mvc",
            "--output",
            directory.Root);

        Assert.Equal(0, result.ExitCode);

        var project = directory.GetPath("shop-mvc");

        Assert.True(File.Exists(Path.Combine(project, "wwwroot", "css", "app.css")));
        Assert.True(File.Exists(Path.Combine(project, "wwwroot", "js", "app.js")));
        Assert.True(File.Exists(Path.Combine(project, "wwwroot", "favicon.svg")));

        var welcome = File.ReadAllText(
            Path.Combine(project, "Views", "Home", "Welcome.cshtml"));
        Assert.Contains("Layout = \"_Layout\"", File.ReadAllText(
            Path.Combine(project, "Views", "_ViewStart.cshtml")));
        Assert.True(File.Exists(Path.Combine(project, "Views", "Shared", "_Layout.cshtml")));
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
