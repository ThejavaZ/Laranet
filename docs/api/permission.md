# Permissions API

`Laranet.Permission` provides optional Identity-based permissions integrated with
native ASP.NET Core Authorization. It does not replace Identity or provide an
authentication engine.

## Installation

```bash
dotnet add package Laranet.Permission
```

Implement `IPermissionDbContext` on an existing Identity context and apply the model:

```csharp
modelBuilder.ApplyLaranetPermissions();
builder.Services.AddLaranetPermissions<AppDbContext>();
```

The main contracts and services are:

- `IPermissionService`
- `IPermissionStore`
- `IPermissionInspectionService`
- `Permission`
- `RolePermission`
- `UserPermission`
- `PermissionAttribute`

```csharp
[Permission("students.view")]
public IActionResult Index() => ...;
```

Permission precedence is direct user denial, direct user grant, role grants, and
finally deny by default. Permission policies are synthesized through the native
Authorization policy provider, while explicitly registered policies always win.

## Optional endpoints

```csharp
app.MapLaranetPermissionEndpoints(requiredPolicy: "permissions.manage");
```

This maps authenticated catalog, role, assignment, and read-only identity audit
endpoints under `/api`. It stays available for compatibility, but the CLI no longer
generates it: `laranet install:permission --endpoints` now generates the same
integration as editable controllers, services, repository, requests, validators, and
views inside your application. The legacy mapping remains:

```bash
laranet install:permission --endpoints
```

The package targets .NET 10 and integrates with ASP.NET Core Identity and EF Core.
