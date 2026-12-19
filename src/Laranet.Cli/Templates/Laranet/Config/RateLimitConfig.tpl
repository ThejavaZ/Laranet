using System.Threading.RateLimiting;

namespace {{RootNamespace}}.Config;

/// <summary>
/// Registers a fixed-window rate limit keyed by remote IP address.
/// </summary>
public static class RateLimitConfig
{
    /// <summary>
    /// The policy name used by <c>app.UseRateLimiter()</c>.
    /// </summary>
    public const string PolicyName = "fixed-window";

    /// <summary>
    /// Registers rate limiting from the <c>RateLimit</c> configuration section.
    /// </summary>
    public static IServiceCollection AddRateLimitConfiguration(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var permitLimit = configuration.GetValue("RateLimit:PermitLimit", 100);
        var windowSeconds = configuration.GetValue("RateLimit:WindowSeconds", 60);

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            options.AddPolicy(PolicyName, context =>
                RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    factory: _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = permitLimit,
                        Window = TimeSpan.FromSeconds(windowSeconds),
                    }));
        });

        return services;
    }
}
