using {{RootNamespace}}.Config;
using {{RootNamespace}}.Database.Seeders;
using {{RootNamespace}}.DbContexts;
using {{RootNamespace}}.Routes;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// One line per concern. Everything lives in Config/ so this file stays an index
// rather than growing into the 300-line Program.cs nobody wants to read.
builder.Services.AddDatabaseConfiguration(builder.Configuration, builder.Environment);
builder.Services.AddIdentityConfiguration();
builder.Services.AddAuthenticationConfiguration(builder.Configuration);
builder.Services.AddCorsConfiguration(builder.Configuration, builder.Environment);
builder.Services.AddRateLimitConfiguration(builder.Configuration);
builder.Services.AddOpenApiConfig();
builder.Services.AddUploadConfiguration(builder.Environment);
builder.Services.AddValidationConfiguration();
builder.Services.AddApplicationServices();
builder.Services.AddControllersWithViews();
builder.Services.AddRazorPages();
builder.Services.AddMemoryCache();

var app = builder.Build();

if (args.Contains("--laranet-seed", StringComparer.Ordinal))
{
    using var scope = app.Services.CreateScope();
    await scope.ServiceProvider.GetRequiredService<AdminSeeder>().RunAsync();

    return;
}

if (app.Configuration.GetValue<bool>("Database:ApplyMigrationsOnStartup"))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
}

if (app.Configuration.GetValue<bool>("Database:SeedOnStartup"))
{
    using var scope = app.Services.CreateScope();
    await scope.ServiceProvider
        .GetRequiredService<AdminSeeder>()
        .RunAsync();
}

app.UseMiddlewareConfiguration();

app.MapApiRoutes();
app.MapWebRoutes();

app.MapGet("/status", () => Results.Ok(new
{
    Application = app.Configuration["Application:Name"] ?? "Application",
    Version = app.Configuration["Application:Version"] ?? "1.0.0",
    Environment = app.Environment.EnvironmentName,
    Status = "Running",
}));

app.MapGet("/health", () => Results.Ok(new { Status = "healthy" }));

app.Run();
