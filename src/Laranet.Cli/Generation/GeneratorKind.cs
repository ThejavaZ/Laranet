namespace Laranet.Cli.Generation;

/// <summary>
/// Identifies a code generator.
/// </summary>
internal enum GeneratorKind
{
    Model,
    Service,
    Controller,
    Middleware,
    Resource,
    Repository,
    Command,
    Query,
    ListQuery,
    Handler,
    DbContext,
    Config,
    ApiResource,
    AdminResource,
    Project,
    Page,
    View,
    Request,
    RequestValidator,
    Entity,
    EntityConfiguration,
    EntityDbSet,
    Enum,
    Mail,
    MailView,
    Component,
}
