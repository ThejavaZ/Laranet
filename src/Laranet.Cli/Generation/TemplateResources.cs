using System.Reflection;

namespace Laranet.Cli.Generation;

/// <summary>
/// Reads the templates embedded in the CLI assembly.
/// </summary>
internal static class TemplateResources
{
    private static readonly Assembly Assembly = typeof(TemplateResources).Assembly;

    /// <summary>
    /// Reads one of the CRUD templates.
    /// </summary>
    /// <param name="name">The template name, without the extension.</param>
    /// <returns>The template content, with normalized line endings.</returns>
    /// <exception cref="InvalidOperationException">The template is not embedded.</exception>
    public static string Crud(string name)
    {
        var resourceName = $"Laranet.Cli.Templates.Crud.{name}.tpl";
        using var stream = Assembly.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException(
                $"The embedded template '{resourceName}' is missing from the CLI assembly.");
        using var reader = new StreamReader(stream);

        return reader.ReadToEnd().Replace("\r\n", "\n", StringComparison.Ordinal);
    }
}
