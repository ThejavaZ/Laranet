using Microsoft.AspNetCore.Http.Features;

namespace {{RootNamespace}}.Config;

/// <summary>
/// Configures the request-size limits used by multipart uploads.
/// </summary>
public static class UploadConfig
{
    /// <summary>
    /// Raises the multipart body limit for upload endpoints.
    /// </summary>
    public static IServiceCollection AddUploadConfiguration(
        this IServiceCollection services)
    {
        services.Configure<FormOptions>(options =>
        {
            options.MultipartBodyLengthLimit = 104857600;
        });

        return services;
    }
}
