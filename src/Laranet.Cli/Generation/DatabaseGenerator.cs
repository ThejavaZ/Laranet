namespace Laranet.Cli.Generation;

/// <summary>
/// Generates a self-contained EF Core context, its design-time factory, isolated
/// entity configurations, and an additive DI registration for one database.
/// </summary>
internal sealed class DatabaseGenerator : IGenerator
{
    /// <inheritdoc />
    public GenerationPlan Create(GenerationContext context)
    {
        var settings = context.Settings ?? new GenerationSettings();
        var entities = settings.Entities ?? [];
        var profile = DatabaseProjectProfile.Detect(
            context.OutputDirectory,
            context.BaseNamespace);

        var contextName = NameNormalizer.EnsureSuffix(context.Name, "Context");
        var shortName = contextName[..^"Context".Length];
        var connectionKey = settings.ConnectionName ?? contextName;

        var contextTarget = GeneratorSupport.ResolveTarget(context, "DbContexts");
        var rootConfigurations = GeneratorSupport.ResolveTarget(context, "Configurations");
        (string Directory, string Namespace) configurationTarget = (
            Path.Combine(rootConfigurations.Directory, shortName),
            $"{rootConfigurations.Namespace}.{shortName}");
        var factoryTarget = GeneratorSupport.ResolveTarget(context, "Factories");
        var registrationTarget = GeneratorSupport.ResolveTarget(context, "Configuration");

        var files = new List<GeneratedFile>
        {
            new(
                Path.Combine(contextTarget.Directory, $"{contextName}.cs"),
                DatabaseTemplates.Context(
                    context,
                    contextTarget.Namespace,
                    contextName,
                    entities,
                    configurationTarget.Namespace,
                    profile.ModelsNamespace)),
            new(
                Path.Combine(factoryTarget.Directory, $"{contextName}Factory.cs"),
                DatabaseTemplates.Factory(
                    factoryTarget.Namespace,
                    contextTarget.Namespace,
                    contextName,
                    settings.Provider,
                    connectionKey,
                    profile.UsesPomeloMySql)),
            new(
                Path.Combine(registrationTarget.Directory, $"{shortName}DatabaseConfig.cs"),
                DatabaseTemplates.Registration(
                    registrationTarget.Namespace,
                    contextTarget.Namespace,
                    contextName,
                    shortName,
                    connectionKey,
                    settings.Provider,
                    profile.UsesLaranetConventions,
                    profile.UsesPomeloMySql)),
        };

        foreach (var entity in entities)
        {
            files.Add(new GeneratedFile(
                Path.Combine(configurationTarget.Directory, $"{entity}Configuration.cs"),
                DatabaseTemplates.Configuration(
                    configurationTarget.Namespace,
                    entity,
                    profile.ModelsNamespace)));
        }

        return new GenerationPlan(context.Name, files);
    }
}
