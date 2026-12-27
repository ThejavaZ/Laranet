namespace Laranet.Cli.Generation;

/// <summary>
/// Optional settings used by generators that expose additional profiles.
/// </summary>
internal sealed record GenerationSettings(
    MediatorKind Mediator = MediatorKind.None,
    CqrsProfile Profile = CqrsProfile.Simple,
    bool WithHandler = false,
    bool WithTests = false,
    IReadOnlyList<CrudField>? Fields = null,
    DatabaseProvider Provider = DatabaseProvider.SqlServer,
    IReadOnlyList<string>? Entities = null,
    IReadOnlyList<string>? Sections = null,
    ProjectGenerationSettings? Project = null,
    ControllerProfile ControllerProfile = ControllerProfile.Api,
    bool WithInterface = false,
    bool ListQuery = false,
    string? ConnectionName = null,
    IReadOnlyList<string>? EnumValues = null,
    string? EnumUnderlyingType = null,
    bool EnumFlags = false,
    bool MailWithView = false);

/// <summary>
/// Settings used when generating a new project.
/// </summary>
/// <param name="Template">The project template.</param>
/// <param name="Layout">The project or repository layout.</param>
/// <param name="IncludeSolution">Whether to create a solution file.</param>
/// <param name="Packages">The Laranet packages to reference.</param>
/// <param name="Database">The database provider used by the generated project.</param>
/// <param name="IncludeDockerCompose">Whether to generate docker-compose.yml and .env files.</param>
internal sealed record ProjectGenerationSettings(
    ProjectTemplate Template,
    ProjectLayout Layout,
    bool IncludeSolution,
    IReadOnlyList<string> Packages,
    DatabaseProvider Database = DatabaseProvider.Sqlite,
    bool IncludeDockerCompose = true);

/// <summary>
/// Identifies the external mediator contract emitted by a generator.
/// </summary>
internal enum MediatorKind
{
    None,
    MediatR,
    Wolverine,
}

/// <summary>
/// Identifies the action conventions emitted by the controller generator.
/// </summary>
internal enum ControllerProfile
{
    Api,
    Mvc,
}

/// <summary>
/// Identifies the organization profile used by CQRS generators.
/// </summary>
internal enum CqrsProfile
{
    Simple,
    Standard,
    Clean,
}

/// <summary>
/// Identifies the provider-specific API emitted by the DbContext generator.
/// </summary>
internal enum DatabaseProvider
{
    SqlServer,
    Postgres,
    MySql,
    Sqlite,
    MariaDb,
}
