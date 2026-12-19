using Laranet.AspNetCore.Validation;

namespace {{RootNamespace}}.Config;

/// <summary>
/// Registers FluentValidation validators and the controller action filter.
/// </summary>
/// <remarks>
/// The filter comes from <c>Laranet.AspNetCore.Validation</c>. The application only
/// owns its validators; validation behavior is not reimplemented here. Minimal API
/// projects can keep using the package without the MVC filter.
/// </remarks>
public static class ValidationConfig
{
    /// <summary>
    /// Scans the application assembly for validators and attaches the action filter,
    /// returning a 400 with a <see cref="Microsoft.AspNetCore.Mvc.ValidationProblemDetails"/>
    /// body before an invalid action runs.
    /// </summary>
    public static IServiceCollection AddValidationConfiguration(this IServiceCollection services)
    {
        return services.AddLaranetValidation(typeof(ValidationConfig).Assembly);
    }
}
