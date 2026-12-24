using Microsoft.AspNetCore.Http.Features;

namespace {{RootNamespace}}.Config;

/// <summary>
/// Configures multipart uploads and the private storage directory.
/// </summary>
/// <remarks>
/// <c>Storage/</c> sits outside <c>wwwroot/</c> so uploaded files are never exposed
/// by the static file middleware. Serve them through an authenticated/authorized
/// endpoint that resolves the path with <see cref="ResolveUploadsPath"/> and checks
/// ownership before streaming the file; never map <c>Storage/</c> as a static root.
/// </remarks>
public static class UploadConfig
{
    /// <summary>The maximum multipart request size, in bytes (100 MB).</summary>
    public const long MaxUploadBytes = 104857600;

    /// <summary>
    /// Raises the multipart body limit and ensures the upload directory exists.
    /// </summary>
    public static IServiceCollection AddUploadConfiguration(
        this IServiceCollection services,
        IWebHostEnvironment environment)
    {
        Directory.CreateDirectory(ResolveUploadsPath(environment));
        Directory.CreateDirectory(ResolveLogsPath(environment));

        services.Configure<FormOptions>(options =>
        {
            options.MultipartBodyLengthLimit = MaxUploadBytes;
        });

        return services;
    }

    /// <summary>
    /// Gets the absolute path of the private uploads directory.
    /// </summary>
    public static string ResolveUploadsPath(IWebHostEnvironment environment) =>
        Path.Combine(environment.ContentRootPath, "Storage", "uploads");

    /// <summary>
    /// Gets the absolute path of the application logs directory.
    /// </summary>
    public static string ResolveLogsPath(IWebHostEnvironment environment) =>
        Path.Combine(environment.ContentRootPath, "Storage", "logs");
}
