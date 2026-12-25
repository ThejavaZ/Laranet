using System.CommandLine;

namespace Laranet.Cli.Commands;

/// <summary>
/// Creates the migration commands that wrap the pinned EF Core tools.
/// </summary>
internal static class MigrationCommands
{
    /// <summary>
    /// Creates the migrate command.
    /// </summary>
    /// <param name="output">The output writer.</param>
    /// <param name="error">The error writer.</param>
    /// <returns>The command.</returns>
    public static Command CreateMigrate(TextWriter output, TextWriter error)
    {
        var path = CreatePathOption();
        var context = CreateContextOption();

        var command = new Command("migrate", "Applies pending EF Core migrations.");
        command.Options.Add(path);
        command.Options.Add(context);
        command.SetAction(parseResult =>
            MigrationRunner.Run(parseResult, path, null, fresh: false, output, error, contextOption: context));

        return command;
    }

    /// <summary>
    /// Creates the migrate:fresh command.
    /// </summary>
    /// <param name="output">The output writer.</param>
    /// <param name="error">The error writer.</param>
    /// <returns>The command.</returns>
    public static Command CreateMigrateFresh(TextWriter output, TextWriter error)
    {
        var path = CreatePathOption();
        var context = CreateContextOption();
        var seed = new Option<bool>("--seed")
        {
            Description = "Runs the administrator seeder after recreating the database.",
        };

        var command = new Command(
            "migrate:fresh",
            "Drops the database, reapplies every migration and optionally seeds it.");
        command.Options.Add(path);
        command.Options.Add(context);
        command.Options.Add(seed);
        command.SetAction(parseResult =>
            MigrationRunner.Run(parseResult, path, seed, fresh: true, output, error, contextOption: context));

        return command;
    }

    /// <summary>
    /// Creates the make:migration command.
    /// </summary>
    /// <param name="output">The output writer.</param>
    /// <param name="error">The error writer.</param>
    /// <returns>The command.</returns>
    public static Command CreateMakeMigration(TextWriter output, TextWriter error)
    {
        var name = new Argument<string?>("name")
        {
            Description = "The migration name, such as AddProduct.",
            Arity = ArgumentArity.ZeroOrOne,
        };
        var path = CreatePathOption();
        var context = CreateContextOption();

        var command = new Command(
            "make:migration",
            "Adds an EF Core migration under Database/Migrations.");

        command.Arguments.Add(name);
        command.Options.Add(path);
        command.Options.Add(context);
        command.SetAction(parseResult =>
            MigrationRunner.AddMigration(parseResult, name, path, output, error, contextOption: context));

        return command;
    }

    private static Option<string> CreatePathOption() => new("--path", "-p")
    {
        Description = "The project directory to migrate. Defaults to the current directory.",
        DefaultValueFactory = _ => ".",
    };

    private static Option<string?> CreateContextOption() => new("--context", "-c")
    {
        Description =
            "The fully qualified DbContext type when the project has multiple contexts. " +
            "Migrations are kept under Database/Migrations/<Context>.",
    };
}
