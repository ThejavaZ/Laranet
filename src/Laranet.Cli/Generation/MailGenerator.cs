namespace Laranet.Cli.Generation;

/// <summary>
/// Generates an editable <c>IMailable</c> class for <c>Laranet.Mail</c>.
/// </summary>
internal sealed class MailGenerator : IGenerator
{
    /// <inheritdoc />
    public GenerationPlan Create(GenerationContext context)
    {
        var target = GeneratorSupport.ResolveTarget(context, "Mail");
        var typeName = NameNormalizer.EnsureSuffix(context.Name, "Mail");
        var subject = typeName.EndsWith("Mail", StringComparison.Ordinal)
            ? typeName[..^"Mail".Length]
            : typeName;
        var fields = context.Settings?.Fields ?? [];

        if (fields.Any(field => field.Name == "To"))
        {
            throw new CliException("A mail field cannot be named 'To'; it conflicts with the recipient.");
        }

        var parameters = string.Concat(fields.Select(field => $", {field.Declaration} {field.Name}"));
        var textBody = fields.Count == 0
            ? "\"STUB — write the plain-text body.\""
            : "$\"" + string.Join("\\n", fields.Select(field => $"{field.Name}: {{{field.Name}}}")) + "\"";
        var htmlBody = fields.Count == 0
            ? "\"<p>STUB — write the HTML body.</p>\""
            : "$\"" + string.Join(string.Empty, fields.Select(field => $"<p>{field.Name}: {{{field.Name}}}</p>")) + "\"";

        var content = GeneratorSupport.Render(
            GeneratorKind.Mail,
            context,
            target.Namespace,
            typeName,
            (ns, name) => TemplateRenderer.Render(
                TemplateResources.Generator("mail"),
                new Dictionary<string, string>
                {
                    ["Namespace"] = ns,
                    ["Name"] = name,
                    ["Parameters"] = parameters,
                    ["Subject"] = subject,
                    ["TextBody"] = textBody,
                    ["HtmlBody"] = htmlBody,
                }));

        return new GenerationPlan(context.Name, [
            new GeneratedFile(Path.Combine(target.Directory, $"{typeName}.cs"), content),
        ]);
    }
}
