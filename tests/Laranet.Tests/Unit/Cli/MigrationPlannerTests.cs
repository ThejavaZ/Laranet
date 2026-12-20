using Laranet.Cli;
using Laranet.Cli.Commands;
using Laranet.Tests.TestSupport;

namespace Laranet.Tests.Unit.Cli;

public class MigrationPlannerTests
{
    [Fact]
    public void Create_ShouldRestoreToolAndApplyMigrations()
    {
        var steps = MigrationPlanner.Create(fresh: false, seed: false, supportsSeed: true);

        Assert.Equal(
            ["restore", "tool restore", "ef database update"],
            steps.Select(step => step.Arguments));
    }

    [Fact]
    public void Create_ShouldDropAndReapply_WhenFresh()
    {
        var steps = MigrationPlanner.Create(fresh: true, seed: false, supportsSeed: true);

        Assert.Equal(
            ["restore", "tool restore", "ef database drop --force", "ef database update"],
            steps.Select(step => step.Arguments));
    }

    [Fact]
    public void Create_ShouldSeedAfterReapplying()
    {
        var steps = MigrationPlanner.Create(fresh: true, seed: true, supportsSeed: true);

        Assert.Equal(
            [
                "restore",
                "tool restore",
                "ef database drop --force",
                "ef database update",
                "run --no-build -- --laranet-seed",
            ],
            steps.Select(step => step.Arguments));
        Assert.Equal(
            "false",
            steps[^1].Environment!["Database__SeedOnStartup"]);
    }

    [Fact]
    public void Create_ShouldRejectSeed_WhenProjectCannotSeed()
    {
        var exception = Assert.Throws<CliException>(
            () => MigrationPlanner.Create(fresh: true, seed: true, supportsSeed: false));

        Assert.Contains("--laranet-seed", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void DetectProvider_ShouldReadGeneratedDatabaseConfig()
    {
        using var directory = new TemporaryDirectory();
        Directory.CreateDirectory(Path.Combine(directory.Root, "Config"));
        File.WriteAllText(
            Path.Combine(directory.Root, "Config", "DatabaseConfig.cs"),
            "options.UseSqlite(connectionString);");

        Assert.Equal("UseSqlite", MigrationPlanner.DetectProvider(directory.Root));
    }

    [Fact]
    public void DetectProvider_ShouldReturnNull_ForOtherProjects()
    {
        using var directory = new TemporaryDirectory();

        Assert.Null(MigrationPlanner.DetectProvider(directory.Root));
    }
}
