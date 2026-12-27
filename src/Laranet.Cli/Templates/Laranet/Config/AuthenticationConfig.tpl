using System.Text;
using {{RootNamespace}}.DbContexts;
using {{RootNamespace}}.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;

namespace {{RootNamespace}}.Config;

/// <summary>
/// Registers ASP.NET Core Identity and JWT bearer authentication.
/// </summary>
public static class AuthenticationConfig
{
    /// <summary>Identity cookie scheme used by the web views.</summary>
    public const string WebScheme = "Identity.Application";

    /// <summary>
    /// Registers Identity with password and lockout policies suited to an admin-facing
    /// application.
    /// </summary>
    public static IServiceCollection AddIdentityConfiguration(
        this IServiceCollection services)
    {
        services.AddIdentity<User, IdentityRole>(options =>
            {
                options.User.RequireUniqueEmail = true;

                options.Password.RequiredLength = 12;
                options.Password.RequireNonAlphanumeric = true;
                options.Password.RequireDigit = true;
                options.Password.RequireUppercase = true;

                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
            })
            .AddEntityFrameworkStores<AppDbContext>()
            .AddDefaultTokenProviders();

        // Web views use the Identity cookie; /api/Auth/* keeps issuing JWT tokens.
        services.ConfigureApplicationCookie(options =>
        {
            options.LoginPath = "/login";
            options.LogoutPath = "/logout";
            options.AccessDeniedPath = "/login";
            options.Cookie.HttpOnly = true;
            options.Cookie.SameSite = SameSiteMode.Lax;
            options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
            options.ExpireTimeSpan = TimeSpan.FromHours(8);
            options.SlidingExpiration = true;
        });

        return services;
    }

    /// <summary>
    /// Registers JWT bearer authentication using the <c>Auth</c> configuration section.
    /// </summary>
    /// <exception cref="InvalidOperationException">
    /// <c>Auth:Secret</c> is missing or shorter than 32 characters.
    /// </exception>
    public static IServiceCollection AddAuthenticationConfiguration(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var secret = configuration["Auth:Secret"];

        if (string.IsNullOrWhiteSpace(secret) || secret.Length < 32)
        {
            throw new InvalidOperationException(
                "Auth:Secret is missing or shorter than 32 characters. Set it with " +
                "\"dotnet user-secrets set \\\"Auth:Secret\\\" \\\"<value>\\\"\" or with " +
                "the Auth__Secret environment variable. Never commit it.");
        }

        var issuer = configuration["Auth:Issuer"] ?? "{{RootNamespace}}";
        var audience = configuration["Auth:Audience"] ?? "{{RootNamespace}}.Client";
        var accessTokenMinutes = int.TryParse(
            configuration["Auth:AccessTokenMinutes"],
            out var configuredMinutes)
            ? configuredMinutes
            : 15;

        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = issuer,
                    ValidateAudience = true,
                    ValidAudience = audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(
                        Encoding.UTF8.GetBytes(secret)),
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromMinutes(1),
                };

                options.Events = new JwtBearerEvents
                {
                    OnChallenge = async context =>
                    {
                        // Return a ProblemDetails body instead of the default empty 401.
                        context.HandleResponse();
                        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                        context.Response.ContentType = "application/problem+json";
                        await context.Response.WriteAsJsonAsync(new
                        {
                            type = "https://tools.ietf.org/html/rfc9110#section-15.5.2",
                            title = "Unauthorized",
                            status = StatusCodes.Status401Unauthorized,
                            code = "auth.unauthenticated",
                        });
                    },
                };
            });

        services.AddAuthorization();

        // AddIdentity registers its own authentication defaults for the cookie scheme.
        // PostConfigure runs after every Configure, so the JWT scheme is guaranteed to
        // win regardless of registration order.
        services.PostConfigure<AuthenticationOptions>(options =>
        {
            options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
            options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            options.DefaultForbidScheme = JwtBearerDefaults.AuthenticationScheme;
            options.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
        });

        return services;
    }

    /// <summary>
    /// Gets the configured access-token lifetime.
    /// </summary>
    public static TimeSpan GetAccessTokenLifetime(IConfiguration configuration) =>
        int.TryParse(configuration["Auth:AccessTokenMinutes"], out var minutes) && minutes > 0
            ? TimeSpan.FromMinutes(minutes)
            : TimeSpan.FromMinutes(15);
}
