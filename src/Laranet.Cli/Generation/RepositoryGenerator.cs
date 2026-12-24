namespace Laranet.Cli.Generation;

/// <summary>
/// Generates an optional repository scaffold and, optionally, its interface.
/// </summary>
internal sealed class RepositoryGenerator : IGenerator
{
    /// <inheritdoc />
    public GenerationPlan Create(GenerationContext context)
    {
        var target = GeneratorSupport.ResolveTarget(context, "Repositories");
        var typeName = NameNormalizer.EnsureSuffix(context.Name, "Repository");
        var files = new List<GeneratedFile>();

        if (context.Settings?.WithInterface == true)
        {
            files.Add(new GeneratedFile(
                Path.Combine(target.Directory, $"I{typeName}.cs"),
                CodeTemplates.RepositoryInterface(target.Namespace, typeName)));

            var implementation = context.Templates.Find(GeneratorKind.Repository) is not null
                ? GeneratorSupport.Render(
                    GeneratorKind.Repository,
                    context,
                    target.Namespace,
                    typeName,
                    CodeTemplates.Repository)
                : CodeTemplates.RepositoryWithInterface(target.Namespace, typeName);

            files.Add(new GeneratedFile(
                Path.Combine(target.Directory, $"{typeName}.cs"),
                implementation));

            return new GenerationPlan(context.Name, files);
        }

        files.Add(new GeneratedFile(
            Path.Combine(target.Directory, $"{typeName}.cs"),
            GeneratorSupport.Render(
                GeneratorKind.Repository,
                context,
                target.Namespace,
                typeName,
                CodeTemplates.Repository)));

        return new GenerationPlan(context.Name, files);
    }
}
