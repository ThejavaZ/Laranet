namespace Laranet.Cli.Generation;

/// <summary>
/// Shared helpers for convention-based code generators.
/// </summary>
internal static class GeneratorSupport
{
    private static readonly IReadOnlyDictionary<string, string[]> LaranetFolders =
        new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            ["Models"] = ["App", "Models"],
            ["Contracts"] = ["App", "Http", "Contracts"],
            ["Enums"] = ["App", "Enums"],
            ["Mail"] = ["App", "Mail"],
            ["Controllers"] = ["App", "Http", "Controllers"],
            ["Services"] = ["App", "Services"],
            ["Services/Interfaces"] = ["App", "Services", "Interfaces"],
            ["Repository"] = ["App", "Http", "Repository"],
            ["Repositories"] = ["App", "Http", "Repository"],
            ["Extensions"] = ["App", "Extensions"],
            ["Middleware"] = ["App", "Middleware"],
            ["Configuration"] = ["Config"],
            ["DbContexts"] = ["Database", "DbContexts"],
            ["Configurations"] = ["Database", "Configurations"],
            ["Factories"] = ["Database", "Factories"],
            ["Seeders"] = ["Database", "Seeders"],
        };

    /// <summary>
    /// Resolves the target directory and namespace for convention folders.
    /// </summary>
    /// <param name="context">The generation inputs.</param>
    /// <param name="folders">The convention folders, such as <c>Models</c>.</param>
    /// <returns>The directory and namespace for the generated file.</returns>
    public static (string Directory, string Namespace) ResolveTarget(
        GenerationContext context,
        params string[] folders)
    {
        if (context.Flat || folders.Length == 0)
        {
            return (context.OutputDirectory, context.BaseNamespace);
        }

        var effective = folders;

        if (LaranetProjectDetector.IsLaranetProject(context.OutputDirectory) &&
            LaranetFolders.TryGetValue(string.Join('/', folders), out var mapped))
        {
            effective = mapped;
        }

        return (
            Path.Combine([context.OutputDirectory, .. effective]),
            $"{context.BaseNamespace}.{string.Join('.', effective)}");
    }

    /// <summary>
    /// Renders the user override for a generator, or the built-in template.
    /// </summary>
    /// <param name="kind">The generator whose template should be resolved.</param>
    /// <param name="context">The generation inputs.</param>
    /// <param name="namespace">The namespace for the generated file.</param>
    /// <param name="typeName">The normalized type name.</param>
    /// <param name="builtIn">The built-in template renderer.</param>
    /// <returns>The rendered content.</returns>
    public static string Render(
        GeneratorKind kind,
        GenerationContext context,
        string @namespace,
        string typeName,
        Func<string, string, string> builtIn)
    {
        return context.Templates.Find(kind) is { } template
            ? TemplateRenderer.Render(template, @namespace, typeName)
            : builtIn(@namespace, typeName);
    }
}
