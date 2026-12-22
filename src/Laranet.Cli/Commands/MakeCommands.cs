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
            input,
            alias: "mm");

        yield return Create(
            "make:service",
            "Generates a service class.",
            GeneratorKind.Service,
            output,
            error,
            input,
            alias: "ms");

        yield return Create(
            "make:controller",
            "Generates an ASP.NET Core controller.",
            GeneratorKind.Controller,
            output,
            error,
            input,
            alias: "mc");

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

        yield return Create(
            "make:page",
            "Generates a Razor page with a route derived from its path.",
            GeneratorKind.Page,
            output,
            error,
            input,
            RouteNameParser.NormalizePath);

        yield return Create(
            "make:view",
            "Generates a Razor view.",
            GeneratorKind.View,
            output,
            error,
            input,
            RouteNameParser.NormalizePath);

        yield return CreateRequest(output, error, input);

        yield return CreateEntity(output, error, input);

        yield return ApiResourceCommand.Create(output, error, input);

        yield return CrudCommand.Create(output, error, input);

        yield return Create(
            "make:repository",
            "Generates an optional repository scaffold. Use it only when the abstraction is justified.",
            GeneratorKind.Repository,
            output,
            error,
            input,
            alias: "mrepo");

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
        TextReader input,
        Func<string, string>? nameFactory = null,
        string? alias = null)
    {
        var arguments = new GeneratorArguments(
            CommandSymbols.Name("The name of the type to generate."),
            CommandSymbols.Output(),
            CommandSymbols.Namespace(),
            CommandSymbols.Force(),
            CommandSymbols.DryRun(),
            CommandSymbols.Flat(),
            CommandSymbols.Interactive());

        var command = CommandSymbols.CreateGeneratorCommand(name, description, arguments, alias);

        command.SetAction(
            parseResult => GeneratorRunner.Run(
                kind,
                parseResult,
                arguments,
                input,
                output,
                error,
                nameFactory: nameFactory));

        return command;
    }

    private static Command CreateRequest(
        TextWriter output,
        TextWriter error,
        TextReader input)
    {
        var arguments = new GeneratorArguments(
            CommandSymbols.Name("The request name."),
            CommandSymbols.Output(),
            CommandSymbols.Namespace(),
            CommandSymbols.Force(),
            CommandSymbols.DryRun(),
            CommandSymbols.Flat(),
            CommandSymbols.Interactive());
        var fields = new Option<string?>("--fields")
        {
            Description =
                "The request fields as Name:type pairs separated by commas. " +
                "Defaults to Name:string.",
        };

        var command = CommandSymbols.CreateGeneratorCommand(
            "make:request",
            "Generates a request DTO and its FluentValidation validator.",
            arguments);

        command.Options.Add(fields);

        command.SetAction(parseResult => GeneratorRunner.Run(
            GeneratorKind.Request,
            parseResult,
            arguments,
            input,
            output,
            error,
            parse => new GenerationSettings(
                Fields: CrudFieldParser.Parse(parse.GetValue(fields)))));

        return command;
    }

    private static Command CreateEntity(
        TextWriter output,
        TextWriter error,
        TextReader input)
    {
        var arguments = new GeneratorArguments(
            CommandSymbols.Name("The persisted entity name."),
            CommandSymbols.Output(),
            CommandSymbols.Namespace(),
            CommandSymbols.Force(),
            CommandSymbols.DryRun(),
            CommandSymbols.Flat(),
            CommandSymbols.Interactive());
        var fields = new Option<string?>("--fields")
        {
            Description =
                "The entity fields as Name:type pairs separated by commas. " +
                "Inherited Laranet fields are ignored.",
        };

        var command = CommandSymbols.CreateGeneratorCommand(
            "make:entity",
            "Generates a persisted entity, its EF configuration and its DbSet.",
            arguments,
            alias: "me");

        command.Options.Add(fields);

        command.SetAction(parseResult => GeneratorRunner.Run(
            GeneratorKind.Entity,
            parseResult,
            arguments,
            input,
            output,
            error,
            parse => new GenerationSettings(
                Fields: CrudFieldParser.Parse(parse.GetValue(fields)))));

        return command;
    }
}
