# Dependency Injection

Laranet does not ship a dependency injection container, a service locator, or a
mandatory registration helper. Applications use
`Microsoft.Extensions.DependencyInjection`, the same as any other .NET application.

## Registration helpers in integration packages

Core `Laranet` remains intentionally empty (ADR-0005) and does not provide an
`AddLaranet()` method or a container. Integrations that actually own services expose
their own explicit registration methods:

- `AddLaranetValidation(params Assembly[])` in `Laranet.AspNetCore.Validation` scans
  only the assemblies supplied by the caller.
- `AddLaranetHttp(...)` in `Laranet.Http` registers a typed `HttpClient`.
- `AddLaranetAdmin(...)` and `AddLaranetAdminAuthentication(...)` in
  `Laranet.Admin.AspNetCore` use add-if-absent (`TryAdd*`) registrations.

Navigating the native container directly:

- Keeps the middleware order, lifetimes, and options under the application's control.
- Avoids hiding framework configuration behind a wrapper.
- Prevents Laranet from owning the application lifecycle.

A proposed opt-in `AddLaranet()` convention scanner for application repositories and
services is documented in [ADR-0020](../architecture/decisions/0020-opt-in-convention-based-service-registration.md)
(Accepted; implementation in progress). Explicit registrations would always win.

## Registering application services today

The generated `laranet` template registers its example repositories and services one
line at a time in `Config/ServicesConfig.cs`:

```csharp
services.AddScoped<IUserRepository, UserRepository>();
services.AddScoped<IUserService, UserService>();
```

Scoped lifetime matters: repositories consume a scoped `DbContext`, so a singleton would
outlive it and hold a disposed context.

## Registering EF Core

Register the `DbContext` with the native EF Core API:

```csharp
var connectionString = builder.Configuration.GetConnectionString("Catalog");

builder.Services.AddDbContext<CatalogDbContext>(options =>
    options.UseSqlite(connectionString));
```

`PaginateAsync` is an extension method on `IQueryable<T>`. It does not need to be
registered:

```csharp
app.MapGet("/products", async (
    CatalogDbContext db,
    CancellationToken cancellationToken) =>
{
    var products = await db.Products
        .OrderBy(product => product.Id)
        .PaginateAsync(cancellationToken: cancellationToken);

    return products.ToHttpResult();
});
```

## Lifetimes

Use the standard lifetimes:

| Lifetime | Typical use |
| --- | --- |
| `Singleton` | Stateless services and configuration. |
| `Scoped` | Per-request services, such as a `DbContext`. |
| `Transient` | Lightweight, short-lived services. |

`DbContext` is scoped by default with `AddDbContext`. Do not resolve it from a
singleton or store it in a static field.

## Minimal API dependencies

Minimal APIs inject services through parameters that the framework resolves:

```csharp
app.MapGet("/products/{id:int}", async (
    int id,
    CatalogDbContext db,
    CancellationToken cancellationToken) =>
{
    var product = await db.Products.FindAsync([id], cancellationToken);

    return product is null ? Results.NotFound() : Results.Ok(product);
});
```

## MVC controllers

Controllers receive dependencies through constructor injection:

```csharp
[ApiController]
[Route("products")]
public sealed class ProductsController(CatalogDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<Product>>> Get(
        CancellationToken cancellationToken)
    {
        var page = await db.Products
            .OrderBy(product => product.Id)
            .PaginateAsync(cancellationToken: cancellationToken);

        return Ok(page);
    }
}
```

## Testing

Because Laranet does not register hidden services, tests can construct the objects they
need directly. Prefer a real `DbContext` for integration tests and fakes only for
boundaries that the test actually needs.

## Related

- [Core concepts](core-concepts.md)
- [Extensibility](extensibility.md)
- [ASP.NET Core dependency injection](https://learn.microsoft.com/aspnet/core/fundamentals/dependency-injection)
