# Web API

`Laranet.Web` provides an optional, thin route facade for ASP.NET Core. It makes
route declarations compact without replacing endpoint routing, middleware,
authorization, model binding, or OpenAPI.

## Installation

```bash
dotnet add package Laranet.Web
```

## Route declarations

```csharp
using Laranet.Web;

app.MapLaranetRoutes(() =>
{
    Route.Get("/", HomeController.Welcome);
    Route.Get("/health", () => Results.Ok(new { Status = "healthy" }));

    Route.Group("/api/admin", group =>
    {
        group.Get("/users", AdminController.Users)
            .Name("admin.users.index")
            .RequireAuthorization();
    });
});
```

Supported methods are `Get`, `Post`, `Put`, `Patch`, and `Delete`. Handlers remain
ordinary delegates, including handlers with parameters bound by ASP.NET Core.

| Laranet declaration | Native behavior |
| --- | --- |
| `Name("...")` | `WithName(...)` |
| `Middleware(filter)` | `AddEndpointFilter(...)` |
| `RequireAuthorization()` | ASP.NET Core authorization convention |
| `WithMetadata(...)` | Endpoint metadata |

`Laranet.Web` is not a new HTTP server or dispatcher. Existing controllers and
Minimal APIs continue to work alongside these declarations, and routes remain
inspectable with `laranet route:list`.
