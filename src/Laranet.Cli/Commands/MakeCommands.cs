using System.CommandLine;
using Laranet.Cli.Generation;

namespace Laranet.Cli.Commands;

/// <summary>
/// Creates the code generation commands.
/// </summary>
internal static class MakeCommands
{
    public static IEnumerable<Command> Create(
        TextWriter output,
        TextWriter error,
        TextReader input)
    {
        yield return Create(
            "make:model",
            "Generates a model class.",
            GeneratorKind.Model,
            output,
            error,
            input);

        yield return Create(
            "make:service",
            "Generates a service class.",
            GeneratorKind.Service,
            output,
            error,
            input);

        yield return Create(
            "make:controller",
            "Generates an ASP.NET Core controller.",
            GeneratorKind.Controller,
            output,
            error,
            input);

        yield return Create(
            "make:middleware",
            "Generates an ASP.NET Core middleware.",
            GeneratorKind.Middleware,
            output,
            error,
            input);

        yield return Create(
            "make:all",
            "Generates a model, a service, and a controller together.",
            GeneratorKind.Resource,
            output,
            error,
            input);

        yield return ApiResourceCommand.Create(output, error, input);

        yield return CrudCommand.Create(output, error, input);

        yield return Create(
            "make:repository",
            "Generates an optional repository scaffold. Use it only when the abstraction is justified.",
            GeneratorKind.Repository,
            output,
            error,
            input);

        foreach (var command in CqrsCommands.Create(output, error, input))
        {
            yield return command;
        }

        foreach (var command in DatabaseCommands.Create(output, error, input))
        {
            yield return command;
        }

        yield return AdminResourceCommand.Create(output, error, input);
        yield return AdminInstallCommand.Create(output, error, input);
        yield return AdminUserCommand.Create(output, error, input);
        yield return AdminCheckCommand.Create(output, error);
    }

    private static Command Create(
        string name,
        string description,
        GeneratorKind kind,
        TextWriter output,
        TextWriter error,
        TextReader input)
    {
        var arguments = new GeneratorArguments(
            CommandSymbols.Name("The name of the type to generate."),
            CommandSymbols.Output(),
            CommandSymbols.Namespace(),
            CommandSymbols.Force(),
            CommandSymbols.DryRun(),
            CommandSymbols.Flat(),
            CommandSymbols.Interactive());

        var command = CommandSymbols.CreateGeneratorCommand(name, description, arguments);

        command.SetAction(
            parseResult => GeneratorRunner.Run(
                kind,
                parseResult,
                arguments,
                input,
                output,
                error));

        return command;
    }
}
