using System.CommandLine;
using Laranet.Cli.Generation;

namespace Laranet.Cli.Commands;

/// <summary>
/// Resolves the values shared by generator commands, including their interactive
/// fallback when a value is missing or invalid.
/// </summary>
internal static class InputResolver
{
    /// <summary>
    /// Resolves a type name from the command line, prompting when interactive.
    /// </summary>
    /// <param name="parseResult">The parsed command line.</param>
    /// <param name="name">The name argument.</param>
    /// <param name="interaction">The interactive session, when enabled.</param>
    /// <param name="fallback">The value used when no name was supplied.</param>
    /// <returns>The normalized name.</returns>
    public static string ResolveName(
        ParseResult parseResult,
        Argument<string?> name,
        ConsoleInteraction? interaction,
        string fallback = "")
    {
        var rawName = parseResult.GetValue(name);

        return interaction is not null && string.IsNullOrWhiteSpace(rawName)
            ? interaction.AskUntil("Name: ", NameNormalizer.Normalize)
            : NameNormalizer.Normalize(rawName ?? fallback);
    }

    /// <summary>
    /// Resolves a namespace from the command line or the nearest project, prompting
    /// when interactive and neither source yields a valid value.
    /// </summary>
    /// <param name="parseResult">The parsed command line.</param>
    /// <param name="namespaceOption">The namespace option.</param>
    /// <param name="interaction">The interactive session, when enabled.</param>
    /// <param name="outputDirectory">The directory used to infer a namespace.</param>
    /// <returns>The resolved namespace.</returns>
    public static string ResolveNamespace(
        ParseResult parseResult,
        Option<string?> namespaceOption,
        ConsoleInteraction? interaction,
        string outputDirectory)
    {
        try
        {
            return NamespaceResolver.Resolve(
                outputDirectory,
                parseResult.GetValue(namespaceOption));
        }
        catch (CliException) when (interaction is not null)
        {
            return interaction.AskUntil("Namespace: ", value =>
            {
                NamespaceResolver.Validate(value);

                return value;
            });
        }
    }

    /// <summary>
    /// Resolves a DbContext type from the command line or the nearest project,
    /// prompting when interactive and no explicit type was supplied.
    /// </summary>
    /// <param name="parseResult">The parsed command line.</param>
    /// <param name="contextOption">The DbContext option.</param>
    /// <param name="interaction">The interactive session, when enabled.</param>
    /// <param name="outputDirectory">The directory used to discover a context.</param>
    /// <returns>The resolved DbContext type.</returns>
    public static string ResolveContext(
        ParseResult parseResult,
        Option<string?> contextOption,
        ConsoleInteraction? interaction,
        string outputDirectory)
    {
        var explicitContext = parseResult.GetValue(contextOption);

        try
        {
            return DbContextResolver.Resolve(outputDirectory, explicitContext);
        }
        catch (CliException) when (
            interaction is not null && string.IsNullOrWhiteSpace(explicitContext))
        {
            return interaction.AskUntil("DbContext: ", value =>
            {
                DbContextResolver.Validate(value);

                return value.Trim();
            });
        }
    }
}
