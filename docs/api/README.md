# API Reference

This section is the reference for the public API of the Laranet packages that ship
code. It complements the XML documentation in the source code and the package
READMEs.

| Page | Package | Status |
| --- | --- | --- |
| [Core](core.md) | `Laranet` | Published, intentionally empty |
| [Data](data.md) | `Laranet.Data` | Published |
| [Integrations](integrations.md) | `Laranet.EntityFrameworkCore`, `Laranet.AspNetCore` | Published |
| [HTTP](http.md) | `Laranet.Http` | Published |
| [Validation](validation.md) | `Laranet.AspNetCore.Validation` | Published (Minimal APIs and MVC) |
| [Web](web.md) | `Laranet.Web` | Published |
| [Dependency Injection](dependency-injection.md) | `Laranet.DependencyInjection` | Published |
| [Permissions](permission.md) | `Laranet.Permission` | Published |
| [Admin](admin.md) | `Laranet.Admin` | Published, experimental |
| [Admin ASP.NET Core](admin-aspnetcore.md) | `Laranet.Admin.AspNetCore` | Published, experimental |
| [Admin EF Core](admin-entityframeworkcore.md) | `Laranet.Admin.EntityFrameworkCore` | Published, experimental |

## How to read this reference

- The namespace of each type is stated explicitly. Laranet does not use global
  namespaces.
- Behavior that depends on a database provider is documented as such.
- Exceptions are part of the contract. They are listed with the conditions that
  trigger them.
- Examples are ordinary C# and can be adapted to a Minimal API, MVC, or console
  application.

## Source of truth

The XML documentation generated from the source is the definitive reference for
parameter names, nullability, and exception conditions. This section explains the
intent and shows the common combinations.

## Experimental API

The Admin packages are published in `0.4.15` but remain experimental and outside the
stable compatibility promise. Their contracts are documented here so applications can
evaluate them accurately. The [roadmap](../roadmap/README.md) tracks future evolution.
`Laranet.Http` and `Laranet.AspNetCore.Validation` are also documented here and ship
with `0.4.15`.

## Related

- [Package overview](../packages/README.md)
- [Data access guide](../guides/data-access.md)
- [Pagination guide](../guides/pagination.md)
