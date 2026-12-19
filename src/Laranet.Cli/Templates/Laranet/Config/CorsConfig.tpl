namespace {{RootNamespace}}.Config;

/// <summary>
/// Registers the CORS policy used by the application.
/// </summary>
public static class CorsConfig
{
    /// <summary>
    /// The name of the registered policy.
    /// </summary>
    public const string PolicyName = "CorsPolicy";

    /// <summary>
    /// In Development any origin is allowed for convenience. In every other environment
    /// only the origins listed in <c>Cors:AllowedOrigins</c> are allowed; when the list
    /// is empty no external origin is enabled, which is safer than allowing all.
    /// </summary>
    public static IServiceCollection AddCorsConfiguration(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        // Get<string[]>() splits on commas: an empty variable returns [""], so blanks are
        // filtered out and only real origins remain (empty = no external origins).
        string[] allowedOrigins = (configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
                ?? Array.Empty<string>())
            .Where(origin => !string.IsNullOrWhiteSpace(origin))
            .Select(origin => origin.Trim().TrimEnd('/'))
            .ToArray();

        services.AddCors(options =>
        {
            options.AddPolicy(PolicyName, builder =>
            {
                if (environment.IsDevelopment())
                {
                    builder.AllowAnyOrigin()
                           .AllowAnyMethod()
                           .AllowAnyHeader();
                }
                else
                {
                    // With no origins configured no origin rule is added: cross-origin
                    // requests stay blocked by default.
                    builder.WithOrigins(allowedOrigins)
                           .AllowAnyMethod()
                           .AllowAnyHeader();
                }
            });
        });

        return services;
    }
}
