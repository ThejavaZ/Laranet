# Laranet.Web

Optional Laravel-style route declarations for ASP.NET Core. It is a thin facade over
`IEndpointRouteBuilder`: every declaration becomes an ordinary endpoint, so the native
middleware pipeline, authorization, model binding, and OpenAPI all keep working.

## Installation

```bash
dotnet add package Laranet.Web
```

## Usage

Map the declarations where you would map endpoints. The scope exists only for the
duration of the callback, so nothing leaks between applications or requests.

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

Supported methods are `Get`, `Post`, `Put`, `Patch`, and `Delete`. Handlers are ordinary
delegates: lambdas and method groups both work, including handlers with injected
parameters that ASP.NET Core can bind.

Fluent conventions map directly to native builders:

| Method | Native behavior |
| --- | --- |
| `Name("...")` | `WithName(...)` |
| `Middleware(filter)` | `AddEndpointFilter(...)` |
| `RequireAuthorization()` | ASP.NET Core authorization convention |
| `WithMetadata(...)` | Endpoint metadata |

## What it is not

- Not a new HTTP server or dispatcher. Endpoints are registered on ASP.NET Core.
- Not a replacement for controllers or Minimal APIs. Existing routes keep working.
- Not a route cache. `route:clear` and `route:cache` are deliberately not provided.
- Not dependent on `Laranet` Core or `Laranet.Data`. You can install it alone.

Declare routes in `Routes/Web.cs` and `Routes/Api.cs` to keep them inspectable with
`laranet route:list`.
