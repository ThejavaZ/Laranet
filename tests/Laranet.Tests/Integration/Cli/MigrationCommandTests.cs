using Laranet.Cli;
using Laranet.Tests.TestSupport;

namespace Laranet.Tests.Integration.Cli;

public class MigrationCommandTests
{
    [Fact]
    public void Migrate_ShouldExposeHelp()
    {
        var result = Run("migrate", "--help");

        Assert.Equal(0, result.ExitCode);
        Assert.Contains("Applies pending EF Core migrations.", result.Output, StringComparison.Ordinal);
        Assert.Contains("--path", result.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void MigrateFresh_ShouldExposeSeedOption()
    {
        var result = Run("migrate:fresh", "--help");

        Assert.Equal(0, result.ExitCode);
        Assert.Contains("--seed", result.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void MakeMigration_ShouldExposeCommand()
    {
        var result = Run("make:migration", "--help");

        Assert.Equal(0, result.ExitCode);
        Assert.Contains("Database/Migrations", result.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void Migrate_ShouldFail_WhenProjectHasNoEfConventions()
    {
        using var directory = new TemporaryDirectory();
        File.WriteAllText(
            Path.Combine(directory.Root, "App.csproj"),
            "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup>" +
            "<TargetFramework>net10.0</TargetFramework></PropertyGroup></Project>");

        var result = Run("migrate", "--path", directory.Root);

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("does not use the generated EF Core conventions", result.Error, StringComparison.Ordinal);
    }

    [Fact]
    public void MigrationCommands_ShouldExposeContextOption()
    {
        foreach (var command in new[] { "migrate", "migrate:fresh", "make:migration" })
        {
            var result = Run(command, "--help");

            Assert.Equal(0, result.ExitCode);
            Assert.Contains("--context", result.Output, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void MigrateFresh_ShouldRejectSeedWithContext()
    {
        using var directory = new TemporaryDirectory();
        File.WriteAllText(
            Path.Combine(directory.Root, "App.csproj"),
            "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup>" +
            "<TargetFramework>net10.0</TargetFramework></PropertyGroup></Project>");

        var result = Run(
            "migrate:fresh",
            "--path",
            directory.Root,
            "--context",
            "Test.App.AuditContext",
            "--seed");

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("--seed cannot be combined with --context", result.Error, StringComparison.Ordinal);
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
