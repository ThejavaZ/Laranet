namespace Laranet.Cli.Generation;

/// <summary>
/// Generates a service class and, optionally, its interface.
/// </summary>
internal sealed class ServiceGenerator : IGenerator
{
    /// <inheritdoc />
    public GenerationPlan Create(GenerationContext context)
    {
        var target = GeneratorSupport.ResolveTarget(context, "Services");
        var typeName = NameNormalizer.EnsureSuffix(context.Name, "Service");
        var files = new List<GeneratedFile>();

        if (context.Settings?.WithInterface == true)
        {
            var interfaces = GeneratorSupport.ResolveTarget(
                context,
                "Services",
                "Interfaces");

            files.Add(new GeneratedFile(
                Path.Combine(interfaces.Directory, $"I{typeName}.cs"),
                CodeTemplates.ServiceInterface(interfaces.Namespace, typeName)));

            var implementation = context.Templates.Find(GeneratorKind.Service) is not null
                ? GeneratorSupport.Render(
                    GeneratorKind.Service,
                    context,
                    target.Namespace,
                    typeName,
                    CodeTemplates.Service)
                : CodeTemplates.ServiceWithInterface(
                    target.Namespace,
                    typeName,
                    interfaces.Namespace);

            files.Add(new GeneratedFile(
                Path.Combine(target.Directory, $"{typeName}.cs"),
                implementation));

            return new GenerationPlan(context.Name, files);
        }

        files.Add(new GeneratedFile(
            Path.Combine(target.Directory, $"{typeName}.cs"),
            GeneratorSupport.Render(
                GeneratorKind.Service,
                context,
                target.Namespace,
                typeName,
                CodeTemplates.Service)));

        return new GenerationPlan(context.Name, files);
    }
}
