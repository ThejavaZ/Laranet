# Laranet.Permission

Optional Identity-based roles and permissions for Laranet applications, integrated with
native ASP.NET Core Authorization (ADR-0022). It does **not** replace ASP.NET Core
Identity, create user/role tables, or introduce an authentication engine.

## Installation

```bash
dotnet add package Laranet.Permission
```

## Configure the DbContext

Implement `IPermissionDbContext` on your existing `IdentityDbContext` and apply the
three permission tables in `OnModelCreating`:

```csharp
public sealed class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityDbContext<User, IdentityRole, string>(options), IPermissionDbContext
{
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<UserPermission> UserPermissions => Set<UserPermission>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyLaranetPermissions();
    }
}
```

Then add a single registration line in `Program.cs`:

```csharp
builder.Services.AddLaranetPermissions<AppDbContext>();
```

Create the tables with a normal EF Core migration:
`dotnet ef migrations add AddPermissions`.

## Usage

```csharp
[Permission("students.view")]
[HttpGet]
public IActionResult Index() => ...
```

Equivalent to `[Authorize(Policy = "students.view")]` through a policy provider that
synthesizes permission policies; explicitly registered `AuthorizationOptions` policies
always win.

```csharp
await permissions.CreatePermissionAsync("students.view");
await permissions.AssignToRoleAsync("Administrator", "students.view");
await permissions.AssignToUserAsync(userId, "students.delete");
await permissions.DenyToUserAsync(userId, "students.delete");
var effective = await permissions.GetEffectivePermissionsAsync(userId);
```

Effective permission precedence: **direct user denial > direct user grant > union of
role grants > deny by default**. Roles remain owned by Identity's `RoleManager` and
`AspNetUserRoles`.

Effective permissions are cached in `IMemoryCache` under an in-process version epoch
invalidated on every mutation. Multi-node cache invalidation is not provided in this
version.

### Optional HTTP endpoints

`MapLaranetPermissionEndpoints()` in `Laranet.Permission` maps authenticated routes
under `/api` for the permission catalog, Identity roles, role/user assignments, and
read-only inspection. It remains published for compatibility, but
`laranet install:permission --endpoints` generates the same functionality as editable
application code (controllers, services, repository, requests, validators, and views)
instead of calling this method:

```csharp
app.MapLaranetPermissionEndpoints();
// or require a specific policy:
app.MapLaranetPermissionEndpoints(requiredPolicy: "permissions.manage");
```

| Route | Purpose |
| --- | --- |
| `GET/POST /api/permissions`, `DELETE /api/permissions/{name}` | Permission catalog (`IPermissionService`). |
| `GET/POST /api/roles`, `DELETE /api/roles/{name}` | Identity roles (`RoleManager<IdentityRole>`). |
| `GET/POST/DELETE /api/roles/{roleName}/permissions[/{permissionName}]` | Role permission assignments. |
| `GET/POST/DELETE /api/users/{userId}/permissions[/{permissionName}]` | Direct grants, `.../deny` for explicit denials, and effective permissions. |
| `GET /api/audit/identity` | **Read-only** inspection of Identity and permission tables, capped at 200 rows per table, with token values masked (`***`). |

`laranet install:permission --endpoints` generates `Routes/PermissionEndpoints.cs`
and documents these routes in `docs/PERMISSION.md`.

## Tables

| Table | Responsibility |
| --- | --- |
| `LaranetPermissions` | Permission catalog (unique `Name`). |
| `LaranetRolePermissions` | Role ↔ permission assignments (`AspNetRoles` FK). |
| `LaranetUserPermissions` | Direct user grants and denials (`AspNetUsers` FK). |

## Requirements

- .NET 10
- ASP.NET Core Identity (`IdentityDbContext` with string keys) and EF Core

## License

Laranet is licensed under the [MIT License](https://github.com/TheJavaZ/Laranet/blob/main/LICENSE).
