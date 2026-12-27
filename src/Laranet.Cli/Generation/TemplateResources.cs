using System.Reflection;

namespace Laranet.Cli.Generation;

/// <summary>
/// Reads the templates embedded in the CLI assembly.
/// </summary>
internal static class TemplateResources
{
    private static readonly Assembly Assembly = typeof(TemplateResources).Assembly;

    /// <summary>
    /// Reads one of the code generator templates.
    /// </summary>
    /// <param name="name">The template name, without the extension.</param>
    /// <returns>The template content, with normalized line endings.</returns>
    /// <exception cref="InvalidOperationException">The template is not embedded.</exception>
    public static string Generator(string name) =>
        Read($"Laranet.Cli.Templates.Generators.{name}.tpl");

    /// <summary>
    /// Reads one of the CRUD templates.
    /// </summary>
    /// <param name="name">The template name, without the extension.</param>
    /// <returns>The template content, with normalized line endings.</returns>
    /// <exception cref="InvalidOperationException">The template is not embedded.</exception>
    public static string Crud(string name)
    {
        return Read($"Laranet.Cli.Templates.Crud.{name}.tpl");
    }

    /// <summary>
    /// Reads an installer template.
    /// </summary>
    /// <param name="name">The template name, without the extension.</param>
    /// <returns>The template content, with normalized line endings.</returns>
    /// <exception cref="InvalidOperationException">The template is not embedded.</exception>
    public static string Installer(string name) =>
        Read($"Laranet.Cli.Templates.Installers.{name.Replace('/', '.')}.tpl");

    /// <summary>
    /// Reads one of the template files of the <c>laranet</c> project template.
    /// </summary>
    /// <param name="path">
    /// The template path without the extension, using '/' as the separator.
    /// </param>
    /// <returns>The template content, with normalized line endings.</returns>
    /// <exception cref="InvalidOperationException">The template is not embedded.</exception>
    public static string Laranet(string path)
    {
        return Read(
            $"Laranet.Cli.Templates.Laranet.{path.Replace('/', '.')}.tpl");
    }

    /// <summary>
    /// Reads a binary asset embedded in the <c>laranet</c> project template.
    /// </summary>
    /// <param name="path">The template path using '/' as the separator and including the extension.</param>
    /// <returns>The raw asset bytes.</returns>
    /// <exception cref="InvalidOperationException">The asset is not embedded.</exception>
    public static byte[] Binary(string path)
    {
        using var stream = Assembly.GetManifestResourceStream(
            $"Laranet.Cli.Templates.Laranet.{path.Replace('/', '.')}")
            ?? throw new InvalidOperationException(
                $"The embedded asset '{path}' is missing from the CLI assembly.");
        using var memory = new MemoryStream();
        stream.CopyTo(memory);

        return memory.ToArray();
    }

    private static string Read(string resourceName)
    {
        using var stream = Assembly.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException(
                $"The embedded template '{resourceName}' is missing from the CLI assembly.");
        using var reader = new StreamReader(stream);

        return reader.ReadToEnd().Replace("\r\n", "\n", StringComparison.Ordinal);
    }
}
