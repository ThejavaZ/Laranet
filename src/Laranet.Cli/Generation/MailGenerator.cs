namespace Laranet.Cli.Generation;

/// <summary>
/// Generates an editable <c>IMailable</c> class for <c>Laranet.Mail</c> and, with
/// <c>--view</c>, its Razor HTML view under <c>Views/Mail/</c>.
/// </summary>
internal sealed class MailGenerator : IGenerator
{
    /// <inheritdoc />
    public GenerationPlan Create(GenerationContext context)
    {
        var target = GeneratorSupport.ResolveTarget(context, "Mail");
        var viewTarget = GeneratorSupport.ResolveTarget(context, "Views", "Mail");
        var typeName = NameNormalizer.EnsureSuffix(context.Name, "Mail");
        var subject = typeName.EndsWith("Mail", StringComparison.Ordinal)
            ? typeName[..^"Mail".Length]
            : typeName;
        var fields = context.Settings?.Fields ?? [];
        var withView = context.Settings?.MailWithView == true;

        if (fields.Any(field => field.Name == "To"))
        {
            throw new CliException("A mail field cannot be named 'To'; it conflicts with the recipient.");
        }

        var parameters = string.Concat(fields.Select(field => $", {field.Declaration} {field.Name}"));
        var textBody = fields.Count == 0
            ? "\"STUB — write the plain-text body.\""
            : "$\"" + string.Join("\\n", fields.Select(field => $"{field.Name}: {{{field.Name}}}")) + "\"";
        var htmlBody = withView
            ? "null"
            : fields.Count == 0
                ? "\"<p>STUB — write the HTML body.</p>\""
                : "$\"" + string.Join(string.Empty, fields.Select(field => $"<p>{field.Name}: {{{field.Name}}}</p>")) + "\"";
        var viewName = withView
            ? $"\n\n    public string? ViewName => \"{subject}\";"
            : string.Empty;

        var mailable = GeneratorSupport.Render(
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
                    ["ViewName"] = viewName,
                }));

        var files = new List<GeneratedFile>
        {
            new(Path.Combine(target.Directory, $"{typeName}.cs"), mailable),
        };

        if (withView)
        {
            var viewBody = fields.Count == 0
                ? "    <p>STUB — write your email content.</p>"
                : string.Join("\n", fields.Select(field =>
                    $"    <p><strong>{field.Name}:</strong> @Model.{field.Name}</p>"));

            var view = GeneratorSupport.Render(
                GeneratorKind.MailView,
                context,
                viewTarget.Namespace,
                subject,
                (_, _) => TemplateRenderer.Render(
                    TemplateResources.Generator("mailview"),
                    new Dictionary<string, string>
                    {
                        ["Namespace"] = target.Namespace,
                        ["Name"] = typeName,
                        ["Subject"] = subject,
                        ["Body"] = viewBody,
                    }));

            files.Add(new GeneratedFile(
                Path.Combine(viewTarget.Directory, $"{subject}.cshtml"),
                view));
        }

        return new GenerationPlan(context.Name, files);
    }
}
