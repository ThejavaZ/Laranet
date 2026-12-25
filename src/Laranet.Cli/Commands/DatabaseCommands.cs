using System.CommandLine;
using Laranet.Cli.Generation;

namespace Laranet.Cli.Commands;

/// <summary>
/// Creates the database and configuration generation commands.
/// </summary>
internal static class DatabaseCommands
{
    public static IEnumerable<Command> Create(
        TextWriter output,
        TextWriter error,
        TextReader input)
    {
        yield return CreateDbContext(output, error, input);
        yield return CreateConfig(output, error, input);
    }

    private static Command CreateDbContext(
        TextWriter output,
        TextWriter error,
        TextReader input)
    {
        var arguments = new DbContextArguments(
            CommandSymbols.Name("The DbContext name."),
            CommandSymbols.Output(),
            CommandSymbols.Namespace(),
            new Option<string>("--provider")
            {
                Description = "The provider: sqlserver (default), postgres, mysql, mariadb, or sqlite.",
                DefaultValueFactory = _ => "sqlserver",
            },
            new Option<string?>("--entities")
            {
                Description = "Comma-separated entity type names.",
            },
            new Option<string?>("--connection")
            {
                Description =
                    "The ConnectionStrings:<key> name used by this context. " +
                    "Defaults to the context name, e.g. CatalogContext.",
            },
            CommandSymbols.Force(),
            CommandSymbols.DryRun(),
            CommandSymbols.Flat("Places files directly in the output directory."),
            CommandSymbols.Interactive());
        var command = CreateCommand(
            "make:dbcontext",
            "Generates an EF Core DbContext, configurations, and design-time factory.",
            arguments);

        command.SetAction(
            parseResult => GeneratorRunner.Run(
                GeneratorKind.DbContext,
                parseResult,
                arguments,
                input,
                output,
                error,
                parse => new GenerationSettings(
                    Provider: ParseProvider(parse.GetValue(arguments.Provider)),
                    Entities: ParseEntities(parse.GetValue(arguments.Entities)),
                    ConnectionName: ParseConnectionName(parse.GetValue(arguments.Connection)))));

        return command;
    }

    private static Command CreateConfig(
        TextWriter output,
        TextWriter error,
        TextReader input)
    {
        var arguments = new ConfigArguments(
            CommandSymbols.Name("The options name."),
            CommandSymbols.Output(),
            CommandSymbols.Namespace(),
            new Option<string[]>("--section")
            {
                Description = "A configuration section key. Repeat for named option registrations.",
                Arity = ArgumentArity.ZeroOrMore,
            },
            CommandSymbols.Force(),
            CommandSymbols.DryRun(),
            CommandSymbols.Flat("Places files directly in the output directory."),
            CommandSymbols.Interactive());
        var command = CreateCommand(
            "make:config",
            "Generates native options and configuration registration code.",
            arguments);

        command.SetAction(
            parseResult => GeneratorRunner.Run(
                GeneratorKind.Config,
                parseResult,
                arguments,
                input,
                output,
                error,
                parse => new GenerationSettings(
                    Sections: parse.GetValue(arguments.Sections) ?? [])));

        return command;
    }

    private static Command CreateCommand(
        string name,
        string description,
        GeneratorArguments arguments)
    {
        var command = CommandSymbols.CreateGeneratorCommand(name, description, arguments);

        if (arguments is DbContextArguments dbContext)
        {
            command.Options.Add(dbContext.Provider);
            command.Options.Add(dbContext.Entities);
            command.Options.Add(dbContext.Connection);
        }
        else if (arguments is ConfigArguments config)
        {
            command.Options.Add(config.Sections);
        }

        return command;
    }

    private static DatabaseProvider ParseProvider(string? value)
    {
        return value?.Trim().ToLowerInvariant() switch
        {
            "sqlserver" => DatabaseProvider.SqlServer,
            "postgres" => DatabaseProvider.Postgres,
            "mysql" => DatabaseProvider.MySql,
            "mariadb" => DatabaseProvider.MariaDb,
            "sqlite" => DatabaseProvider.Sqlite,
            _ => throw new CliException(
                "The provider must be one of: sqlserver, postgres, mysql, mariadb, sqlite."),
        };
    }

    private static string? ParseConnectionName(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var key = value.Trim();

        if (!char.IsLetter(key[0]) && key[0] != '_' ||
            !key.All(character => char.IsLetterOrDigit(character) || character == '_'))
        {
            throw new CliException(
                $"'{value}' is not a valid connection string key. " +
                "Use letters, digits, and underscores.");
        }

        return key;
    }

    private static IReadOnlyList<string> ParseEntities(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return [];
        }

        return value
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(NameNormalizer.Normalize)
            .Distinct(StringComparer.Ordinal)
            .ToArray();
    }

}

internal sealed record DbContextArguments(
    Argument<string?> Name,
    Option<string> Output,
    Option<string?> Namespace,
    Option<string> Provider,
    Option<string?> Entities,
    Option<string?> Connection,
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

internal sealed record ConfigArguments(
    Argument<string?> Name,
    Option<string> Output,
    Option<string?> Namespace,
    Option<string[]> Sections,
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
