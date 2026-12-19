namespace Laranet.Cli.Generation;

/// <summary>
/// Replaces placeholders in a template with the supplied values.
/// </summary>
/// <remarks>
/// Templates use <c>{{Token}}</c> placeholders. The tuple overload takes the literal
/// token including its braces, which is what the existing templates already pass; the
/// dictionary overload takes bare names and is convenient for external template files.
/// </remarks>
internal static class TemplateRenderer
{
    /// <summary>
    /// Replaces the supplied literal tokens in a template.
    /// </summary>
    /// <param name="template">The template content.</param>
    /// <param name="replacements">The tokens and their values.</param>
    /// <returns>The rendered content.</returns>
    public static string Render(
        string template,
        params (string Token, string Value)[] replacements)
    {
        ArgumentNullException.ThrowIfNull(template);

        var content = template;

        foreach (var (token, value) in replacements)
        {
            content = content.Replace(token, value, StringComparison.Ordinal);
        }

        return content;
    }

    /// <summary>
    /// Replaces <c>{{Name}}</c> placeholders using bare token names.
    /// </summary>
    /// <param name="template">The template content.</param>
    /// <param name="values">The token names and their values, without braces.</param>
    /// <returns>The rendered content.</returns>
    public static string Render(
        string template,
        IReadOnlyDictionary<string, string> values)
    {
        ArgumentNullException.ThrowIfNull(values);

        return Render(
            template,
            [.. values.Select(value => ($"{{{{{value.Key}}}}}", value.Value))]);
    }

    /// <summary>
    /// Replaces the two placeholders shared by the simple code templates.
    /// </summary>
    /// <param name="template">The template content.</param>
    /// <param name="namespace">The namespace for the generated file.</param>
    /// <param name="name">The normalized type name.</param>
    /// <returns>The rendered content.</returns>
    public static string Render(string template, string @namespace, string name)
    {
        return Render(
            template,
            ("{{Namespace}}", @namespace),
            ("{{Name}}", name));
    }
}
