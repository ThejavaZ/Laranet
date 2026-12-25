using System.CommandLine;
using Laranet.Cli.Generation;

namespace Laranet.Cli.Commands;

/// <summary>
/// Executes the migration commands from parsed command-line input.
/// </summary>
internal static class MigrationRunner
{
    /// <summary>
    /// Runs a migration operation.
    /// </summary>
    /// <param name="parseResult">The parsed command line.</param>
    /// <param name="pathOption">The path option.</param>
    /// <param name="seedOption">The seed option, when available.</param>
    /// <param name="fresh">Whether the database is recreated from scratch.</param>
    /// <param name="output">The output writer.</param>
    /// <param name="error">The error writer.</param>
    /// <param name="processes">An optional process runner for tests.</param>
    /// <param name="contextOption">The optional DbContext selector.</param>
    /// <returns>The exit code.</returns>
    public static int Run(
        ParseResult parseResult,
        Option<string> pathOption,
        Option<bool>? seedOption,
        bool fresh,
        TextWriter output,
        TextWriter error,
        IMigrationProcessRunner? processes = null,
        Option<string?>? contextOption = null)
    {
        return CliGuard.Run(
            () => Execute(
                parseResult,
                pathOption,
                seedOption,
                fresh,
                output,
                error,
                processes,
                contextOption),
            error);
    }

    /// <summary>
    /// Adds a migration to a generated project.
    /// </summary>
    /// <param name="parseResult">The parsed command line.</param>
    /// <param name="nameArgument">The migration name argument.</param>
    /// <param name="pathOption">The path option.</param>
    /// <param name="output">The output writer.</param>
    /// <param name="error">The error writer.</param>
    /// <param name="processes">An optional process runner for tests.</param>
    /// <param name="contextOption">The optional DbContext selector.</param>
    /// <returns>The exit code.</returns>
    public static int AddMigration(
        ParseResult parseResult,
        Argument<string?> nameArgument,
        Option<string> pathOption,
        TextWriter output,
        TextWriter error,
        IMigrationProcessRunner? processes = null,
        Option<string?>? contextOption = null)
    {
        return CliGuard.Run(
            () =>
            {
                var projectFile = ProjectResolver.Resolve(
                    parseResult.GetValue(pathOption) ?? ".");
                var projectDirectory = Path.GetDirectoryName(projectFile)!;
                var name = NameNormalizer.Normalize(parseResult.GetValue(nameArgument) ?? string.Empty);
                var context = contextOption is null
                    ? null
                    : parseResult.GetValue(contextOption);

                if (context is not null)
                {
                    DbContextResolver.Validate(context);
                }

                var steps = MigrationPlanner.CreateMigration(name, context);
                var runner = processes ?? new DotNetProcessRunner();

                foreach (var step in steps)
                {
                    var exitCode = runner.Run(
                        step.Arguments,
                        projectDirectory,
                        output,
                        error,
                        step.Environment);

                    if (exitCode != 0)
                    {
                        return exitCode;
                    }
                }

                return 0;
            },
            error);
    }

    private static int Execute(
        ParseResult parseResult,
        Option<string> pathOption,
        Option<bool>? seedOption,
        bool fresh,
        TextWriter output,
        TextWriter error,
        IMigrationProcessRunner? processes,
        Option<string?>? contextOption)
    {
        var projectFile = ProjectResolver.Resolve(parseResult.GetValue(pathOption) ?? ".");
        var projectDirectory = Path.GetDirectoryName(projectFile)!;
        var context = contextOption is null
            ? null
            : parseResult.GetValue(contextOption);

        if (context is not null)
        {
            DbContextResolver.Validate(context);
        }

        var seed = seedOption is not null && parseResult.GetValue(seedOption);

        if (seed && context is not null)
        {
            throw new CliException(
                "--seed cannot be combined with --context; the administrator seeder " +
                "uses the default AppDbContext.");
        }

        if (context is null)
        {
            var provider = MigrationPlanner.DetectProvider(projectDirectory);

            if (provider is null)
            {
                throw new CliException(
                    "This project does not use the generated EF Core conventions. " +
                    "Nothing to migrate.");
            }

            var connectionString = AppConfigurationResolver.Get(
                projectDirectory,
                "ConnectionStrings:DefaultConnection",
                "ConnectionStrings__DefaultConnection");

            if (!string.IsNullOrWhiteSpace(connectionString) &&
                !MigrationPlanner.ConnectionStringMatches(provider, connectionString))
            {
                throw new CliException(
                    $"The connection string does not match {provider}. Expected something like " +
                    $"'{MigrationPlanner.ExpectedConnectionExample(provider)}' in " +
                    "ConnectionStrings:DefaultConnection. Check user-secrets and environment variables.");
            }
        }

        var program = Path.Combine(projectDirectory, "Program.cs");
        var supportsSeed = File.Exists(program) &&
            File.ReadAllText(program).Contains("--laranet-seed", StringComparison.Ordinal);
        var steps = MigrationPlanner.Create(fresh, seed, supportsSeed, context);
        var runner = processes ?? new DotNetProcessRunner();

        foreach (var step in steps)
        {
            var exitCode = runner.Run(
                step.Arguments,
                projectDirectory,
                output,
                error,
                step.Environment);

            if (exitCode != 0)
            {
                return exitCode;
            }
        }

        return 0;
    }
}
