using Laranet.Cli;
using Laranet.Tests.TestSupport;

namespace Laranet.Tests.Integration.Cli;

public class RouteListCommandTests
{
    [Fact]
    public void RouteList_ShouldPrintRoutesFromWebAndApiFiles()
    {
        using var directory = new TemporaryDirectory();
        CreateProject(directory.Root);

        var result = Run("route:list", "--path", directory.Root);

        Assert.Equal(0, result.ExitCode);
        Assert.Contains("GET", result.Output);
        Assert.Contains("/health", result.Output);
        Assert.Contains("admin.users.index", result.Output);
        Assert.Contains("/api/products", result.Output);
        Assert.Contains("Web.cs", result.Output);
        Assert.Contains("Api.cs", result.Output);
    }

    [Fact]
    public void RouteList_ShouldWriteJson_WhenJsonIsRequested()
    {
        using var directory = new TemporaryDirectory();
        CreateProject(directory.Root);

        var result = Run("route:list", "--path", directory.Root, "--json");

        Assert.Equal(0, result.ExitCode);
        Assert.StartsWith("[", result.Output.TrimStart(), StringComparison.Ordinal);
        Assert.Contains("\"Path\": \"/health\"", result.Output, StringComparison.Ordinal);
        Assert.Contains("\"Source\": \"Api.cs\"", result.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void RouteList_ShouldFail_WhenNoProjectIsFound()
    {
        using var directory = new TemporaryDirectory();

        var result = Run("route:list", "--path", directory.Root);

        Assert.NotEqual(0, result.ExitCode);
        Assert.Contains("No project found", result.Error, StringComparison.Ordinal);
    }

    private static void CreateProject(string root)
    {
        File.WriteAllText(
            Path.Combine(root, "Sample.csproj"),
            "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup>" +
            "<TargetFramework>net10.0</TargetFramework></PropertyGroup></Project>");

        Directory.CreateDirectory(Path.Combine(root, "Routes"));

        File.WriteAllText(
            Path.Combine(root, "Routes", "Web.cs"),
            """
            using Laranet.Web;

            app.MapLaranetRoutes(() =>
            {
                Route.Get("/health", Health);
                Route.Group("/api/admin", group =>
                {
                    group.Get("/users", Users).Name("admin.users.index");
                });
            });
            """);

        File.WriteAllText(
            Path.Combine(root, "Routes", "Api.cs"),
            """
            using Laranet.Web;

            app.MapLaranetRoutes(() =>
            {
                Route.Get("/api/products", Products);
                Route.Post("/api/products", Products);
            });
            """);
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
