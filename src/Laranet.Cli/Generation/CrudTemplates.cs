using System.Text;

namespace Laranet.Cli.Generation;

/// <summary>
/// Contains the source templates used by <c>make:crud</c>.
/// </summary>
internal static class CrudTemplates
{
    private static readonly string EntityTemplate = TemplateResources.Crud(nameof(EntityTemplate));

    private static readonly string RequestTemplate = TemplateResources.Crud(nameof(RequestTemplate));

    private static readonly string ResponseTemplate = TemplateResources.Crud(nameof(ResponseTemplate));

    private static readonly string SimpleControllerTemplate = TemplateResources.Crud(nameof(SimpleControllerTemplate));

    private static readonly string ServiceTemplate = TemplateResources.Crud(nameof(ServiceTemplate));

    private static readonly string ServiceControllerTemplate = TemplateResources.Crud(nameof(ServiceControllerTemplate));

    private static readonly string RepositoryInterfaceTemplate = TemplateResources.Crud(nameof(RepositoryInterfaceTemplate));

    private static readonly string RepositoryTemplate = TemplateResources.Crud(nameof(RepositoryTemplate));

    private static readonly string CleanServiceTemplate = TemplateResources.Crud(nameof(CleanServiceTemplate));

    private static readonly string RegistrationTemplate = TemplateResources.Crud(nameof(RegistrationTemplate));

    /// <summary>
    /// Generates the entity.
    /// </summary>
    /// <param name="model">The CRUD model.</param>
    /// <returns>The source content.</returns>
    public static string Entity(CrudModel model)
    {
        return TemplateRenderer.Render(
            EntityTemplate,
            ("{{Namespace}}", model.EntityNamespace),
            ("{{Entity}}", model.Entity),
            ("{{Properties}}", EntityProperties(model)));
    }

    /// <summary>
    /// Generates the request DTO.
    /// </summary>
    /// <param name="model">The CRUD model.</param>
    /// <returns>The source content.</returns>
    public static string Request(CrudModel model)
    {
        return TemplateRenderer.Render(
            RequestTemplate,
            ("{{Usings}}", RequestUsings(model)),
            ("{{Namespace}}", model.ContractsNamespace),
            ("{{Entity}}", model.Entity),
            ("{{Properties}}", RequestProperties(model)));
    }

    /// <summary>
    /// Generates the response DTO.
    /// </summary>
    /// <param name="model">The CRUD model.</param>
    /// <returns>The source content.</returns>
    public static string Response(CrudModel model)
    {
        return TemplateRenderer.Render(
            ResponseTemplate,
            ("{{Namespace}}", model.ContractsNamespace),
            ("{{Entity}}", model.Entity),
            ("{{Parameters}}", ResponseParameters(model)));
    }

    /// <summary>
    /// Generates a controller that uses the context directly.
    /// </summary>
    /// <param name="model">The CRUD model.</param>
    /// <returns>The source content.</returns>
    public static string SimpleController(CrudModel model)
    {
        return TemplateRenderer.Render(
            SimpleControllerTemplate,
            ("{{Usings}}", Usings(
                model.ControllerNamespace,
                "Microsoft.AspNetCore.Mvc",
                "Microsoft.EntityFrameworkCore",
                model.EntityNamespace,
                model.ContractsNamespace)),
            ("{{Namespace}}", model.ControllerNamespace),
            ("{{Controller}}", model.Controller),
            ("{{Context}}", model.DbContextReference),
            ("{{Entity}}", model.Entity),
            ("{{EntityVariable}}", model.EntityVariable),
            ("{{Request}}", model.Request),
            ("{{Response}}", model.Response),
            ("{{Route}}", model.Route),
            ("{{Initializers}}", Initializers(model)),
            ("{{Assignments}}", Assignments(model)),
            ("{{ResponseArguments}}", ResponseArguments(model)),
            ("{{IdRoute}}", RouteConstraint(model.KeyType)),
            ("{{KeyType}}", model.KeyType),
            ("{{KeyName}}", model.KeyName),
            ("{{DeleteOperation}}", DeleteOperation(model)));
    }

    /// <summary>
    /// Generates a service that uses the context directly.
    /// </summary>
    /// <param name="model">The CRUD model.</param>
    /// <returns>The source content.</returns>
    public static string Service(CrudModel model)
    {
        return TemplateRenderer.Render(
            ServiceTemplate,
            ("{{Usings}}", Usings(
                model.ServiceNamespace,
                "Microsoft.EntityFrameworkCore",
                model.EntityNamespace,
                model.ContractsNamespace)),
            ("{{Namespace}}", model.ServiceNamespace),
            ("{{Service}}", model.Service),
            ("{{Context}}", model.DbContextReference),
            ("{{Entity}}", model.Entity),
            ("{{EntityVariable}}", model.EntityVariable),
            ("{{Request}}", model.Request),
            ("{{Response}}", model.Response),
            ("{{Initializers}}", Initializers(model)),
            ("{{Assignments}}", Assignments(model)),
            ("{{ResponseArguments}}", ResponseArguments(model)),
            ("{{IdRoute}}", RouteConstraint(model.KeyType)),
            ("{{KeyType}}", model.KeyType),
            ("{{KeyName}}", model.KeyName),
            ("{{DeleteOperation}}", DeleteOperation(model)));
    }

    /// <summary>
    /// Generates a controller that delegates to a service.
    /// </summary>
    /// <param name="model">The CRUD model.</param>
    /// <returns>The source content.</returns>
    public static string ServiceController(CrudModel model)
    {
        return TemplateRenderer.Render(
            ServiceControllerTemplate,
            ("{{Usings}}", Usings(
                model.ControllerNamespace,
                "Microsoft.AspNetCore.Mvc",
                model.ServiceNamespace,
                model.ContractsNamespace)),
            ("{{Namespace}}", model.ControllerNamespace),
            ("{{Controller}}", model.Controller),
            ("{{Service}}", model.Service),
            ("{{EntityVariable}}", model.EntityVariable),
            ("{{Request}}", model.Request),
            ("{{Response}}", model.Response),
            ("{{Route}}", model.Route),
            ("{{IdRoute}}", RouteConstraint(model.KeyType)),
            ("{{KeyType}}", model.KeyType),
            ("{{KeyName}}", model.KeyName));
    }

    /// <summary>
    /// Generates the repository interface used by the clean profile.
    /// </summary>
    /// <param name="model">The CRUD model.</param>
    /// <returns>The source content.</returns>
    public static string RepositoryInterface(CrudModel model)
    {
        return TemplateRenderer.Render(
            RepositoryInterfaceTemplate,
            ("{{Usings}}", Usings(
                model.RepositoryInterfaceNamespace,
                model.EntityNamespace)),
            ("{{Namespace}}", model.RepositoryInterfaceNamespace),
            ("{{RepositoryInterface}}", model.RepositoryInterface),
            ("{{Entity}}", model.Entity),
            ("{{EntityVariable}}", model.EntityVariable),
            ("{{KeyType}}", model.KeyType),
            ("{{KeyName}}", model.KeyName));
    }

    /// <summary>
    /// Generates the EF Core repository used by the clean profile.
    /// </summary>
    /// <param name="model">The CRUD model.</param>
    /// <returns>The source content.</returns>
    public static string Repository(CrudModel model)
    {
        return TemplateRenderer.Render(
            RepositoryTemplate,
            ("{{Usings}}", Usings(
                model.RepositoryNamespace,
                "Microsoft.EntityFrameworkCore",
                model.RepositoryInterfaceNamespace,
                model.EntityNamespace)),
            ("{{Namespace}}", model.RepositoryNamespace),
            ("{{Repository}}", model.Repository),
            ("{{RepositoryInterface}}", model.RepositoryInterface),
            ("{{Context}}", model.DbContextReference),
            ("{{Entity}}", model.Entity),
            ("{{EntityVariable}}", model.EntityVariable),
            ("{{KeyType}}", model.KeyType),
            ("{{KeyName}}", model.KeyName),
            ("{{DeleteOperation}}", DeleteOperation(model)));
    }

    /// <summary>
    /// Generates the service used by the clean profile.
    /// </summary>
    /// <param name="model">The CRUD model.</param>
    /// <returns>The source content.</returns>
    public static string CleanService(CrudModel model)
    {
        return TemplateRenderer.Render(
            CleanServiceTemplate,
            ("{{Usings}}", Usings(
                model.ServiceNamespace,
                model.RepositoryInterfaceNamespace,
                model.EntityNamespace,
                model.ContractsNamespace)),
            ("{{Namespace}}", model.ServiceNamespace),
            ("{{Service}}", model.Service),
            ("{{RepositoryInterface}}", model.RepositoryInterface),
            ("{{Entity}}", model.Entity),
            ("{{EntityVariable}}", model.EntityVariable),
            ("{{Request}}", model.Request),
            ("{{Response}}", model.Response),
            ("{{Initializers}}", Initializers(model)),
            ("{{Assignments}}", Assignments(model)),
            ("{{ResponseArguments}}", ResponseArguments(model)),
            ("{{KeyType}}", model.KeyType),
            ("{{KeyName}}", model.KeyName),
            ("{{DeleteOperation}}", DeleteOperation(model)));
    }

    /// <summary>
    /// Generates the dependency-injection registration extension.
    /// </summary>
    /// <param name="model">The CRUD model.</param>
    /// <param name="registrations">The service registration lines.</param>
    /// <returns>The source content.</returns>
    public static string Registration(
        CrudModel model,
        IReadOnlyList<string> registrations)
    {
        return TemplateRenderer.Render(
            RegistrationTemplate,
            ("{{Usings}}", Usings(
                model.ExtensionsNamespace,
                "Microsoft.Extensions.DependencyInjection",
                model.ServiceNamespace,
                model.RepositoryInterfaceNamespace,
                model.RepositoryNamespace)),
            ("{{Namespace}}", model.ExtensionsNamespace),
            ("{{Entity}}", model.Entity),
            ("{{Registrations}}", string.Join('\n', registrations)));
    }

    private static string EntityProperties(CrudModel model)
    {
        return string.Join(
            '\n',
            model.RequestFields.Select(field =>
                $"    public {field.Declaration} {field.Name} {{ get; set; }}{(field.RequiresDefault ? " = string.Empty;" : string.Empty)}"));
    }

    private static string RequestProperties(CrudModel model)
    {
        var builder = new StringBuilder();

        for (var index = 0; index < model.RequestFields.Count; index++)
        {
            var field = model.RequestFields[index];

            if (index > 0)
            {
                builder.AppendLine();
            }

            if (field.IsRequired)
            {
                builder.AppendLine("    [Required]");
            }

            if (field.IsString)
            {
                builder.AppendLine($"    [StringLength({field.MaxLength ?? 200})]");
            }

            builder
                .Append("    public ")
                .Append(field.Declaration)
                .Append(' ')
                .Append(field.Name)
                .Append(" { get; set; }");

            if (field.RequiresDefault)
            {
                builder.Append(" = string.Empty;");
            }

            builder.AppendLine();
        }

        return builder.ToString().TrimEnd('\r', '\n');
    }

    private static string RequestUsings(CrudModel model)
    {
        return model.RequestFields.Any(field => field.IsString)
            ? Usings(model.ContractsNamespace, "System.ComponentModel.DataAnnotations")
            : string.Empty;
    }

    private static string ResponseParameters(CrudModel model)
    {
        return string.Join(
            ", ",
            new[] { $"{model.KeyType} {model.KeyName}" }.Concat(
                model.ResponseFields
                    .Where(field => field.Name != model.KeyName)
                    .Select(field => $"{field.Declaration} {field.Name}")));
    }

    private static string ResponseArguments(CrudModel model)
    {
        return string.Join(
            ", ",
            new[] { $"{model.EntityVariable}.{model.KeyName}" }.Concat(
                model.ResponseFields
                    .Where(field => field.Name != model.KeyName)
                    .Select(field => $"{model.EntityVariable}.{field.Name}")));
    }

    private static string Initializers(CrudModel model)
    {
        return string.Join(
            '\n',
            model.RequestFields.Select(field =>
                $"            {field.Name} = request.{field.Name},"));
    }

    private static string Assignments(CrudModel model)
    {
        return string.Join(
            '\n',
            model.RequestFields.Select(field =>
                $"        {model.EntityVariable}.{field.Name} = request.{field.Name};"));
    }

    private static string Usings(string current, params string[] namespaces)
    {
        var lines = namespaces
            .Where(value => !string.IsNullOrWhiteSpace(value) && value != current)
            .Distinct(StringComparer.Ordinal)
            .OrderBy(value => value, StringComparer.Ordinal)
            .Select(value => $"using {value};")
            .ToArray();

        return lines.Length == 0
            ? string.Empty
            : string.Join('\n', lines) + "\n\n";
    }

    private static string RouteConstraint(string type)
    {
        return type switch
        {
            "int" => "int",
            "long" => "long",
            "Guid" => "guid",
            _ => "string",
        };
    }

    private static string DeleteOperation(CrudModel model)
    {
        return model.IsSoftDeletable
            ? $"""
                       {model.EntityVariable}.{model.SoftDeleteProperty} = true;
                       {model.EntityVariable}.{model.DeletedAtProperty} = DateTimeOffset.UtcNow;
               """
            : $"db.Set<{model.Entity}>().Remove({model.EntityVariable});";
    }

}
