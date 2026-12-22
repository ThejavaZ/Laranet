using System.CommandLine;

namespace Laranet.Cli.Commands;

/// <summary>
/// Creates the command-line symbols shared by several commands.
/// </summary>
/// <remarks>
/// Every call returns fresh instances. A System.CommandLine symbol belongs to a single
/// command, so symbols must never be reused across commands.
/// </remarks>
internal static class CommandSymbols
{
    /// <summary>
    /// Creates the required name argument.
    /// </summary>
    /// <param name="description">The help text.</param>
    /// <returns>The argument.</returns>
    public static Argument<string?> Name(string description) => new("name")
    {
        Description = description,
        Arity = ArgumentArity.ZeroOrOne,
    };

    /// <summary>
    /// Creates the output directory option.
    /// </summary>
    /// <param name="description">The help text.</param>
    /// <returns>The option.</returns>
    public static Option<string> Output(
        string description = "The output directory. Defaults to the current directory.") => new("--output", "-o")
        {
            Description = description,
            DefaultValueFactory = _ => ".",
        };

    /// <summary>
    /// Creates the namespace option.
    /// </summary>
    /// <param name="description">The help text.</param>
    /// <returns>The option.</returns>
    public static Option<string?> Namespace(
        string description = "The namespace for generated code. Inferred from the nearest project by default.") => new("--namespace", "-n")
        {
            Description = description,
        };

    /// <summary>
    /// Creates the overwrite option.
    /// </summary>
    /// <param name="description">The help text.</param>
    /// <returns>The option.</returns>
    public static Option<bool> Force(
        string description = "Overwrites existing files.") => new("--force", "-f")
        {
            Description = description,
        };

    /// <summary>
    /// Creates the dry-run option.
    /// </summary>
    /// <returns>The option.</returns>
    public static Option<bool> DryRun() => new("--dry-run")
    {
        Description = "Shows the files that would be generated without writing them.",
    };

    /// <summary>
    /// Creates the flat-layout option.
    /// </summary>
    /// <param name="description">The help text.</param>
    /// <returns>The option.</returns>
    public static Option<bool> Flat(
        string description = "Places files directly in the output directory instead of convention folders.") => new("--flat")
        {
            Description = description,
        };

    /// <summary>
    /// Creates the interactive option.
    /// </summary>
    /// <returns>The option.</returns>
    public static Option<bool> Interactive() => new("--interactive", "-i")
    {
        Description = "Prompts for missing values and overwrite confirmation.",
    };

    /// <summary>
    /// Creates a generator command with the symbols shared by every generator.
    /// </summary>
    /// <param name="name">The command name.</param>
    /// <param name="description">The help text.</param>
    /// <param name="arguments">The symbols held by the command.</param>
    /// <param name="alias">An optional short alias for the command.</param>
    /// <returns>The command.</returns>
    public static Command CreateGeneratorCommand(
        string name,
        string description,
        GeneratorArguments arguments,
        string? alias = null)
    {
        var command = new Command(name, description);

        if (alias is not null)
        {
            command.Aliases.Add(alias);
        }

        AddGeneratorSymbols(command, arguments);

        return command;
    }

    /// <summary>
    /// Adds the symbols shared by every generator to a command.
    /// </summary>
    /// <param name="command">The command to populate.</param>
    /// <param name="arguments">The symbols held by the command.</param>
    public static void AddGeneratorSymbols(Command command, GeneratorArguments arguments)
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentNullException.ThrowIfNull(arguments);

        command.Arguments.Add(arguments.Name);
        command.Options.Add(arguments.Output);
        command.Options.Add(arguments.Namespace);
        command.Options.Add(arguments.Force);
        command.Options.Add(arguments.DryRun);
        command.Options.Add(arguments.Flat);
        command.Options.Add(arguments.Interactive);
    }
}
