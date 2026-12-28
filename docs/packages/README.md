# Packages

Laranet is distributed as independent NuGet packages. Install only the modules an
application uses.

| Package | Responsibility | Install | Reference |
| --- | --- | --- | --- |
| `Laranet.Data` | Provider-neutral query search, sorting, filtering, and pagination | `dotnet add package Laranet.Data` | [README](../../src/Laranet.Data/README.md) |
| `Laranet.EntityFrameworkCore` | Asynchronous pagination and optional conventions through EF Core | `dotnet add package Laranet.EntityFrameworkCore` | [README](../../src/Laranet.EntityFrameworkCore/README.md) |
| `Laranet.AspNetCore` | Pagination HTTP headers and Minimal API results | `dotnet add package Laranet.AspNetCore` | [README](../../src/Laranet.AspNetCore/README.md) |
| `Laranet.AspNetCore.Validation` | Optional FluentValidation integration for Minimal APIs and MVC controllers | `dotnet add package Laranet.AspNetCore.Validation` | [README](../../src/Laranet.AspNetCore.Validation/README.md) |
| `Laranet.Web` | Laravel-style route facade over native ASP.NET Core endpoint routing | `dotnet add package Laranet.Web` | [README](../../src/Laranet.Web/README.md) |
| `Laranet.Cli` | Project creation and code generation | `dotnet tool install --global Laranet.Cli` | [README](../../src/Laranet.Cli/README.md) |
| `Laranet.Http` | Typed, cancellation-aware convenience layer with safe retries over `HttpClient` | `dotnet add package Laranet.Http` | [README](../../src/Laranet.Http/README.md) |
| `Laranet.Mail` | Optional Mailable/SMTP integration built on MailKit and ready for Mailpit | `dotnet add package Laranet.Mail` | [README](../../src/Laranet.Mail/README.md) |
| `Laranet.MultiTenancy` | Optional tenant context, resolution, and tenant catalog contracts | `dotnet add package Laranet.MultiTenancy` | [README](../../src/Laranet.MultiTenancy/README.md) |
| `Laranet.MultiTenancy.EntityFrameworkCore` | Optional composable tenant query filters and save-time validation | `dotnet add package Laranet.MultiTenancy.EntityFrameworkCore` | [README](../../src/Laranet.MultiTenancy.EntityFrameworkCore/README.md) |
| `Laranet.Admin` | Provider-neutral admin metadata and adapter contracts | `dotnet add package Laranet.Admin` | [README](../../src/Laranet.Admin/README.md) |
| `Laranet.Admin.AspNetCore` | Razor Pages admin integration | `dotnet add package Laranet.Admin.AspNetCore` | [README](../../src/Laranet.Admin.AspNetCore/README.md) |
| `Laranet.Admin.EntityFrameworkCore` | EF Core admin data adapter | `dotnet add package Laranet.Admin.EntityFrameworkCore` | [README](../../src/Laranet.Admin.EntityFrameworkCore/README.md) |
| `Laranet.DependencyInjection` | Opt-in convention-based service registration | `dotnet add package Laranet.DependencyInjection` | [README](../../src/Laranet.DependencyInjection/README.md) |
| `Laranet.Permission` | Identity-based permissions over native Authorization | `dotnet add package Laranet.Permission` | [README](../../src/Laranet.Permission/README.md) |
| `Laranet` | Core package reserved for shared abstractions | `dotnet add package Laranet` | [README](../../src/Laranet/README.md) |

The `0.4.15` release line has sixteen production packages, including
`Laranet.DependencyInjection`, `Laranet.Permission`, `Laranet.Mail`, and `Laranet.Web`. The Admin
packages are published but remain experimental.

## Dependency boundaries

```text
Laranet.AspNetCore ──► Laranet.Data ◄── Laranet.EntityFrameworkCore

Laranet.AspNetCore.Validation  (independent: ASP.NET Core + FluentValidation,
                                no dependency on other Laranet packages)
```

- `Laranet.Data` does not reference EF Core, ASP.NET Core, or any database provider.
- `Laranet.EntityFrameworkCore` references `Laranet.Data` and EF Core.
- `Laranet.AspNetCore` references `Laranet.Data` and the ASP.NET Core shared
  framework.
- `Laranet.AspNetCore.Validation` references FluentValidation and the ASP.NET Core
  shared framework. It does not reference `Laranet.AspNetCore` or any other Laranet
  package.
- `Laranet.Http` references `Microsoft.Extensions.Http` and does not depend on
  `Laranet.Data`, ASP.NET Core, or a specific API client.
- `Laranet.Cli` is a .NET tool with no runtime dependency on the other packages.
- `Laranet.Admin` is experimental and has no dependency on EF Core, ASP.NET Core, or
  any database provider. Its prototype is validated in
  [`Laranet.Samples.Admin`](../../samples/Laranet.Samples.Admin).
- `Laranet.Admin.AspNetCore` is experimental and depends on `Laranet.Admin` plus the
  ASP.NET Core shared framework. It does not include EF Core or Identity.
- `Laranet.Admin.EntityFrameworkCore` is experimental and depends on `Laranet.Admin`
  and EF Core. It is not required by the provider-neutral core or the Razor package.
- `Laranet` remains small and is not required by the other packages.

## Which package do I need?

| Scenario | Packages |
| --- | --- |
| Query an existing `IQueryable<T>` | `Laranet.Data` |
| Asynchronous EF Core pagination | `Laranet.EntityFrameworkCore` |
| Auditing or soft delete with EF Core | `Laranet.EntityFrameworkCore` |
| Paginated Minimal API or MVC response | `Laranet.AspNetCore` + `Laranet.EntityFrameworkCore` |
| FluentValidation in a Minimal API | `Laranet.AspNetCore.Validation` |
| Call another API with typed requests and responses | `Laranet.Http` |
| Scaffold a new project or generate code | `Laranet.Cli` |

## Examples

- [Console sample](../../samples/Laranet.Samples.Console) uses `Laranet.Data` over
  LINQ to Objects.
- [Web API sample](../../samples/Laranet.Samples.WebApi) combines all three runtime
  packages with EF Core and SQLite.
- [Quick start](../getting-started/quick-start.md)
- [First application](../getting-started/first-application.md)

## API reference

- [Core (`Laranet`)](../api/core.md)
- [Data (`Laranet.Data`)](../api/data.md)
- [Integrations](../api/integrations.md)
- [HTTP (`Laranet.Http`)](../api/http.md)
- [Validation (`Laranet.AspNetCore.Validation`)](../api/validation.md)
- [Admin prototype (`Laranet.Admin`)](../../src/Laranet.Admin/README.md)

## Installation details

See [Installation](../getting-started/installation.md) for prerequisites, local
package sources, and the from-source workflow.

## Compatibility

Supported .NET versions, integration versions, and the provider matrix are documented
under [Compatibility](../compatibility/support-policy.md).
