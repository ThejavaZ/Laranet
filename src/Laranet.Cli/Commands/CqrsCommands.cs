using System.CommandLine;
using Laranet.Cli.Generation;

namespace Laranet.Cli.Commands;

/// <summary>
/// Creates the CQRS code generation commands.
/// </summary>
internal static class CqrsCommands
{
    public static IEnumerable<Command> Create(
        TextWriter output,
        TextWriter error,
        TextReader input)
    {
        yield return CreateRequest(
            "make:command",
            "Generates a command record and, optionally, its handler.",
            GeneratorKind.Command,
            output,
            error,
            input);

        yield return CreateRequest(
            "make:query",
            "Generates a query record and, optionally, its handler.",
            GeneratorKind.Query,
            output,
            error,
            input);

        yield return CreateHandler(output, error, input);
    }

    private static Command CreateRequest(
        string name,
        string description,
        GeneratorKind kind,
        TextWriter output,
        TextWriter error,
        TextReader input)
    {
        var arguments = CreateArguments(includeHandler: true);
        var command = CreateCommand(name, description, arguments);

        command.Options.Add(arguments.WithHandler!);

        if (kind == GeneratorKind.Query)
        {
            SetListQueryAction(command, arguments, output, error, input);
        }
        else
        {
            SetAction(command, kind, arguments, output, error, input);
        }

        return command;
    }

    /// <summary>
    /// Wires <c>make:query</c>, which is either a CQRS query record or, with
    /// <c>--list</c>, the HTTP list query object a list endpoint binds.
    /// </summary>
    private static void SetListQueryAction(
        Command command,
        CqrsArguments arguments,
        TextWriter output,
        TextWriter error,
        TextReader input)
    {
        var list = new Option<bool>("--list")
        {
            Description =
                "Generates an HTTP list query object (XQuery with paging and filters) " +
                "instead of a CQRS query record.",
        };
        var fields = new Option<string?>("--fields")
        {
            Description =
                "Extra nullable filters as Name:type pairs, for --list. " +
                "Defaults to no extra filters.",
        };

        command.Options.Add(list);
        command.Options.Add(fields);

        command.SetAction(parseResult =>
        {
            var isList = parseResult.GetValue(list);

            if (isList)
            {
                ValidateListQueryOptions(parseResult, arguments);
            }

            var rawFields = parseResult.GetValue(fields);

            return GeneratorRunner.Run(
                isList ? GeneratorKind.ListQuery : GeneratorKind.Query,
                parseResult,
                arguments,
                input,
                output,
                error,
                parse => CreateSettings(
                    parse,
                    arguments,
                    isList,
                    isList && rawFields is not null
                        ? CrudFieldParser.Parse(rawFields, allowId: true)
                        : null));
        });
    }

    private static void ValidateListQueryOptions(ParseResult parseResult, CqrsArguments arguments)
    {
        if (!string.Equals(
                parseResult.GetValue(arguments.Mediator),
                "none",
                StringComparison.OrdinalIgnoreCase))
        {
            throw new CliException(
                "--list cannot be combined with --mediator; it generates an HTTP " +
                "query object, not a CQRS query.");
        }

        if (arguments.WithHandler is not null && parseResult.GetValue(arguments.WithHandler))
        {
            throw new CliException("--list cannot be combined with --with-handler.");
        }

        if (parseResult.GetValue(arguments.WithTests))
        {
            throw new CliException("--list cannot be combined with --with-tests.");
        }

        if (!string.Equals(
                parseResult.GetValue(arguments.Profile),
                "simple",
                StringComparison.OrdinalIgnoreCase))
        {
            throw new CliException("--list cannot be combined with --profile.");
        }
    }

    private static Command CreateHandler(
        TextWriter output,
        TextWriter error,
        TextReader input)
    {
        var arguments = CreateArguments(includeHandler: false);
        var command = CreateCommand(
            "make:handler",
            "Generates a handler for a command or query.",
            arguments);

        SetAction(command, GeneratorKind.Handler, arguments, output, error, input);

        return command;
    }

    private static CqrsArguments CreateArguments(bool includeHandler)
    {
        return new CqrsArguments(
            CommandSymbols.Name(includeHandler
                ? "The command or query name."
                : "The command or query type name, including Command or Query."),
            CommandSymbols.Output(),
            CommandSymbols.Namespace(),
            new Option<string>("--mediator")
            {
                Description = "The contract style: none (default), mediatr, or wolverine.",
                DefaultValueFactory = _ => "none",
            },
            new Option<string>("--profile")
            {
                Description = "The organization profile: simple (default), standard, or clean.",
                DefaultValueFactory = _ => "simple",
            },
            includeHandler
                ? new Option<bool>("--with-handler")
                {
                    Description = "Generates the corresponding handler too.",
                }
                : null,
            new Option<bool>("--with-tests")
            {
                Description = "Generates an xUnit test scaffold for the request.",
            },
            CommandSymbols.Force(),
            CommandSymbols.DryRun(),
            CommandSymbols.Flat("Places files directly in the output directory."),
            CommandSymbols.Interactive());
    }

    private static Command CreateCommand(
        string name,
        string description,
        CqrsArguments arguments)
    {
        var command = CommandSymbols.CreateGeneratorCommand(name, description, arguments);

        command.Options.Add(arguments.Mediator);
        command.Options.Add(arguments.Profile);
        command.Options.Add(arguments.WithTests);

        return command;
    }

    private static void SetAction(
        Command command,
        GeneratorKind kind,
        CqrsArguments arguments,
        TextWriter output,
        TextWriter error,
        TextReader input)
    {
        command.SetAction(
            parseResult => GeneratorRunner.Run(
                kind,
                parseResult,
                arguments,
                input,
                output,
                error,
                parse => CreateSettings(parse, arguments)));
    }

    private static GenerationSettings CreateSettings(
        ParseResult parseResult,
        CqrsArguments arguments,
        bool listQuery = false,
        IReadOnlyList<CrudField>? fields = null)
    {
        return new GenerationSettings(
            ParseMediator(parseResult.GetValue(arguments.Mediator)),
            ParseProfile(parseResult.GetValue(arguments.Profile)),
            arguments.WithHandler is not null &&
                parseResult.GetValue(arguments.WithHandler),
            parseResult.GetValue(arguments.WithTests),
            Fields: fields,
            ListQuery: listQuery);
    }

    private static MediatorKind ParseMediator(string? value)
    {
        return value?.Trim().ToLowerInvariant() switch
        {
            "none" => MediatorKind.None,
            "mediatr" => MediatorKind.MediatR,
            "wolverine" => MediatorKind.Wolverine,
            _ => throw new CliException(
                "The mediator must be one of: none, mediatr, wolverine."),
        };
    }

    private static CqrsProfile ParseProfile(string? value)
    {
        return value?.Trim().ToLowerInvariant() switch
        {
            "simple" => CqrsProfile.Simple,
            "standard" => CqrsProfile.Standard,
            "clean" => CqrsProfile.Clean,
            _ => throw new CliException(
                "The profile must be one of: simple, standard, clean."),
        };
    }
}

/// <summary>
/// Holds the command-line symbols used by CQRS generators.
/// </summary>
internal sealed record CqrsArguments(
    Argument<string?> Name,
    Option<string> Output,
    Option<string?> Namespace,
    Option<string> Mediator,
    Option<string> Profile,
    Option<bool>? WithHandler,
    Option<bool> WithTests,
    Option<bool> Force,
    Option<bool> DryRun,
    Option<bool> Flat,
    Option<bool> Interactive) : GeneratorArguments(
        Name,
        Output,
        Namespace,
        Force,
        DryRun,
        Flat,
        Interactive);
