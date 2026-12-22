using Laranet.Cli;
using Laranet.Tests.TestSupport;

namespace Laranet.Tests.Integration.Cli;

public class LaranetLayoutTests
{
    [Fact]
    public void MakeCommands_ShouldUseApplicationLayout_InLaranetProject()
    {
        using var directory = new TemporaryDirectory();
        CreateLaranetProject(directory.Root);

        Assert.Equal(0, Run("make:model", "Product", "--output", directory.Root, "--namespace", "Test.App").ExitCode);
        Assert.Equal(0, Run("make:controller", "Product", "--output", directory.Root, "--namespace", "Test.App").ExitCode);
        Assert.Equal(0, Run("make:repository", "Product", "--output", directory.Root, "--namespace", "Test.App").ExitCode);
        Assert.Equal(0, Run("make:dbcontext", "Store", "--output", directory.Root, "--namespace", "Test.App").ExitCode);

        var model = Path.Combine(directory.Root, "App", "Models", "Product.cs");
        var controller = Path.Combine(
            directory.Root, "App", "Http", "Controllers", "ProductController.cs");
        var repository = Path.Combine(
            directory.Root, "App", "Http", "Repository", "ProductRepository.cs");
        var context = Path.Combine(
            directory.Root, "Database", "DbContexts", "StoreContext.cs");

        Assert.True(File.Exists(model), model);
        Assert.True(File.Exists(controller), controller);
        Assert.True(File.Exists(repository), repository);
        Assert.True(File.Exists(context), context);
        Assert.False(File.Exists(Path.Combine(directory.Root, "Models", "Product.cs")));

        Assert.Contains(
            "namespace Test.App.App.Models;",
            File.ReadAllText(model),
            StringComparison.Ordinal);
        Assert.Contains(
            "namespace Test.App.App.Http.Controllers;",
            File.ReadAllText(controller),
            StringComparison.Ordinal);
    }

    [Fact]
    public void MakeModel_ShouldKeepConventionFolders_InOtherProjects()
    {
        using var directory = new TemporaryDirectory();
        File.WriteAllText(
            Path.Combine(directory.Root, "App.csproj"),
            "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup>" +
            "<TargetFramework>net10.0</TargetFramework></PropertyGroup></Project>");

        var result = Run("make:model", "Product", "--output", directory.Root, "--namespace", "Test.App");

        Assert.Equal(0, result.ExitCode);
        Assert.True(File.Exists(Path.Combine(directory.Root, "Models", "Product.cs")));
    }

    [Fact]
    public void UnknownOption_ShouldSuggestTheMatchingCommandAlias()
    {
        using var output = new StringWriter();
        using var error = new StringWriter();

        var exitCode = CliApplication.Execute(
            ["make:model", "Project", "-mcr"],
            output,
            error);

        Assert.Equal(1, exitCode);
        Assert.Contains("did you mean `laranet mcr <name>`", error.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void CommandAliases_ShouldBeAvailable()
    {
        var result = Run("mcr", "--help");

        Assert.Equal(0, result.ExitCode);
        Assert.Contains("Generates an entity", result.Output, StringComparison.Ordinal);
    }

    private static void CreateLaranetProject(string root)
    {
        File.WriteAllText(
            Path.Combine(root, "App.csproj"),
            "<Project Sdk=\"Microsoft.NET.Sdk.Web\"><PropertyGroup>" +
            "<TargetFramework>net10.0</TargetFramework></PropertyGroup></Project>");
        Directory.CreateDirectory(Path.Combine(root, "Config"));
        File.WriteAllText(Path.Combine(root, "Config", "DatabaseConfig.cs"), "namespace App.Config;\n");
        Directory.CreateDirectory(Path.Combine(root, "App"));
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
