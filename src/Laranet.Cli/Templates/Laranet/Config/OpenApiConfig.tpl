using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;
using Scalar.AspNetCore;

namespace {{RootNamespace}}.Config;

/// <summary>
/// Registers the OpenAPI document and its interactive reference UI.
/// </summary>
public static class OpenApiConfig
{
    /// <summary>
    /// Adds OpenAPI generation with the bearer security scheme already declared.
    /// </summary>
    public static IServiceCollection AddOpenApiConfig(
        this IServiceCollection services)
    {
        services.AddOpenApi(options =>
        {
            options.AddDocumentTransformer((document, context, cancellationToken) =>
            {
                document.Info = new OpenApiInfo
                {
                    Title = "{{RootNamespace}} API",
                    Version = "v1",
                    Description = """
                        HTTP API.

                        All error responses use `application/problem+json` (RFC 7807) with
                        a stable `code` field.
                        """,
                };

                // Allows testing protected endpoints with a JWT.
                document.Components ??= new OpenApiComponents();
                document.Components.SecuritySchemes ??=
                    new Dictionary<string, IOpenApiSecurityScheme>();

                document.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
                {
                    Name = "Authorization",
                    Type = SecuritySchemeType.Http,
                    Scheme = "bearer",
                    BearerFormat = "JWT",
                    In = ParameterLocation.Header,
                    Description = "Enter the JWT token without the 'Bearer ' prefix.",
                };

                document.Security ??= [];
                document.Security.Add(new OpenApiSecurityRequirement
                {
                    [new OpenApiSecuritySchemeReference("Bearer", document)] = [],
                });

                return Task.CompletedTask;
            });
        });

        return services;
    }

    /// <summary>
    /// Maps the OpenAPI document and the Scalar reference UI.
    /// </summary>
    public static WebApplication UseOpenApiConfig(this WebApplication app)
    {
        var title = app.Configuration["Application:Name"] ?? "API";

        app.MapOpenApi();
        app.MapScalarApiReference(options =>
        {
            options.WithTitle(title);
        });

        return app;
    }
}
