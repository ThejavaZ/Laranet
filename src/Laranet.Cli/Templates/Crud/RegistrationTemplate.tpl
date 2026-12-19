{{Usings}}namespace {{Namespace}};

public static class {{Entity}}ServiceCollectionExtensions
{
    public static IServiceCollection Add{{Entity}}Crud(this IServiceCollection services)
    {
{{Registrations}}
        return services;
    }
}
