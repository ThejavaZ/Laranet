# Admin prototype

> **Status:** Experimental prototype. The contracts are not a stable API. The three
> Admin packages are published in `0.4.15` but remain outside the stable compatibility
> promise.

Sprint 20 validates a first administrative use case with:

- `Product` as the managed resource.
- SQLite and EF Core as the data provider.
- Razor Pages as the UI.
- ASP.NET Core Identity and an explicit `Admin.Products` policy.

Run the sample:

```bash
dotnet run --project samples/Laranet.Samples.Admin
```

The sample demonstrates the intended boundary:

```text
Laranet.Admin
    ├── resource metadata
    ├── query and page contracts
    ├── CRUD data adapter contract
    └── authorization hook

Application
    ├── EF Core SQLite adapter
    ├── Razor Pages
    └── ASP.NET Core Identity
```

`Laranet.Admin` does not reference EF Core, ASP.NET Core, Razor, Identity, or a
database provider. The application owns mapping, query composition, persistence,
authentication, authorization, and page rendering.

The experimental `Laranet.Admin.AspNetCore` package can provide the conventional
Razor Pages surface:

```csharp
builder.Services.AddLaranetAdmin(options => options
    .AddResource<ProductAdminResource>()
    .UseEfCore<AdminDbContext>());
builder.Services.AddRazorPages();

app.MapRazorPages();
```

The options callback registers the resource metadata, the EF Core data adapter,
and the resource's base authorization policy — only when the application has not
registered one itself. See
[ADR-0014](../architecture/decisions/0014-reduce-registration-ceremony.md).

It exposes `/admin/{resource}` plus conventional create and edit routes. The
application still provides `IAdminDataAdapter`, resources, authentication, and
authorization policies. The package does not include EF Core or Identity.

## Resource registration

Register typed resources through the generic overload — the definition is built
from `Configure`:

```csharp
builder.Services.AddLaranetAdmin(options => options
    .AddResource<ProductResource>());
```

Standard CRUD resources can skip the class entirely; the model alone is enough
(see [Field inference](#field-inference)):

```csharp
builder.Services.AddLaranetAdmin(options => options
    .AddResourceFromModel<Product>("Admin.Products"));
```

For full manual control, an explicit `AdminResource` literal still works:

```csharp
builder.Services.AddLaranetAdmin(options => options
    .AddResource(ProductAdminResource.Definition));
```

A resource defines fields, filters, actions, and a permission policy name:

```csharp
public static AdminResource Definition { get; } = new(
    "Products",
    typeof(Product),
    [
        new AdminField("Id", "ID", typeof(int), IsKey: true, IsReadOnly: true),
        new AdminField("Name", "Name", typeof(string)),
        new AdminField("Price", "Price", typeof(decimal)),
    ],
    [new AdminFilter("Name", "Name", typeof(string))],
    [
        new AdminAction("Create", "Create product", MutatesData: true),
        new AdminAction("Edit", "Edit product", MutatesData: true),
        new AdminAction("Delete", "Delete product", MutatesData: true),
    ],
    "Admin.Products");
```

For typed resource configuration, the experimental builder provides conventions for
search, filtering, ordering, forms, formatting, and permissions:

```csharp
public sealed class ProductResource : AdminResource<Product>
{
    protected override void Configure(AdminResourceBuilder<Product> resource)
    {
        resource.Field(product => product.Name)
            .Searchable()
            .Orderable();
        resource.Field(product => product.Price)
            .FormatAs("currency");
        resource.Filter(product => product.IsActive);
        resource.Action("Delete", "Delete product", mutatesData: true);
        resource.Permission("Admin.Products");
    }
}
```

The builder produces provider-neutral metadata. It does not execute queries or render
pages, and its exact API remains experimental until a real application validates it.

## Field inference

`AdminResource<TModel>` seeds its fields from the model before `Configure`
runs, so the model stays the single source of truth (ADR-0015):

```csharp
public sealed class ProductResource : AdminResource<Product>
{
    protected override void Configure(AdminResourceBuilder<Product> resource)
    {
        // Only overrides: fields, labels, and validation come from the model.
        resource.Field(product => product.Price).FormatAs("currency");
        resource.Permission("Admin.Products");
    }
}
```

Inferred from the model:

| Source | Result |
| --- | --- |
| Public instance properties (declaration order) | Fields; indexers and static properties are excluded |
| `[Key]` (first key only), otherwise a property named `Id` | Key field |
| `[Required]` | Required |
| `[StringLength]`, `[MaxLength]`, `[MinLength]` | Length limits |
| `[Range]` | Minimum and maximum |
| `[Display(Name)]`, `[Display(Description)]` | Label and help text |
| `[Editable(false)]` or a getter-only property | Read-only |
| `[ScaffoldColumn(false)]` | Field excluded |
| CLR type | Input control (existing type inference) |

Explicit declarations always win: `Field(selector, label)` overrides the
inferred values for that field and preserves the rest. With no configuration at
all a model still produces a complete field surface; actions, filters, and
ordering remain explicit metadata.

## Adapter boundary

Implement `IAdminDataAdapter` in the application or an integration package. The
adapter receives `AdminResource` and `AdminQuery`, then owns provider-specific
filtering, ordering, pagination, mapping, and CRUD. Register it with
`options.AddAdapter(...)`; the EF Core package contributes
`options.UseEfCore<TContext>()` as sugar for `EfCoreAdminDataAdapter`:

```csharp
public interface IAdminDataAdapter
{
    Task<AdminPage> ListAsync(
        AdminResource resource,
        AdminQuery query,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyDictionary<string, object?>?> ReadAsync(
        AdminResource resource,
        object key,
        CancellationToken cancellationToken = default);

    // CreateAsync, UpdateAsync, and DeleteAsync are also required.
}
```

The core contract deliberately does not expose `IQueryable`, `DbContext`, or
provider-specific types.

## Security boundary

Authentication remains the application's decision, and native ASP.NET Core
authorization is the only authorization mechanism. Laranet supports two paths:

| Path | When to use |
| --- | --- |
| **Existing scheme / Identity** | The application already has users, roles, or an external IdP. The panel just calls `Challenge()` and resolves your policies. |
| **Optional standalone login** (`AddLaranetAdminAuthentication(...)`) | A new or internal tool that should not take an Identity dependency. One call registers a cookie login, rate limiting, password reset, and optional TOTP MFA. |

Both paths feed the same `IAdminAuthorization` bridge, so permissions are never
granted by the login itself. See
[ADR-0017](../architecture/decisions/0017-optional-standalone-admin-authentication.md).

The prototype uses Identity and protects every Products page with the
`Admin.Products` policy:

```csharp
builder.Services.AddAuthorizationBuilder()
    .AddPolicy("Admin.Products", policy => policy.RequireAuthenticatedUser());
```

When the resource is registered through `AddLaranetAdmin(options => ...)`, this
base policy is registered automatically with `RequireAuthenticatedUser` —
register it explicitly only to provide stricter requirements.

Per-operation policies such as `Admin.Products.Create` never need registration:
the admin policy provider materializes them from the base policy on demand, so
`[Authorize(Policy = "Admin.Products.Delete")]` and the authorization bridge
resolve them directly. Register an operation policy explicitly only to
specialize a single operation (for example, requiring a role for `Delete`) —
the explicit registration always wins. An application that registers its own
`IAuthorizationPolicyProvider` before `AddLaranetAdmin` keeps it, because the
admin provider uses `TryAdd` (ADR-0016).

`IAdminAuthorization` is only a permission hook: it does not grant access on its
own. Credential storage, cookies, tokens, and audit persistence come from the
authentication path the application registered — Identity, its own scheme, or the
optional standalone flow. Razor Pages supplies native antiforgery protection for
mutating forms.

## The panel

`Laranet.Admin.AspNetCore` ships conventional Razor Pages under `/admin`:

| Route | Page |
| --- | --- |
| `/admin` | Dashboard listing the resources the user is allowed to list |
| `/admin/{resource}` | Resource list with search, filters, and pagination |
| `/admin/{resource}/create` | Create form |
| `/admin/{resource}/{key}` | Record details |
| `/admin/{resource}/{key}/edit` | Edit form |
| `/admin/login` | Login, protected by an in-memory rate limiter |
| `/admin/logout` | Sign out |
| `/admin/password`, `/admin/forgot-password`, `/admin/reset-password` | Password management |
| `/admin/mfa`, `/admin/mfa/setup` | Two-factor authentication |

Every page challenges unauthenticated requests and evaluates the resource's
permission policy through `IAdminAuthorization` before rendering data. The
panel does not ship its own identity store: it authenticates through the
services registered by `AddLaranetAdminAuthentication(...)`, where users are
provided by configuration (`options.AddUser(...)`) or by an application-provided
`IAdminUserStore`. The complete wiring is validated in
[`Laranet.Samples.Admin`](../../samples/Laranet.Samples.Admin).

## Auto-discovery

Resources can be auto-discovered from an assembly using the `AdminResourceAttribute`:

```csharp
[AdminResource(Name = "Products", PermissionPolicy = "Admin.Products")]
public sealed class ProductAdminResource : AdminResource<Product>
{
    protected override void Configure(AdminResourceBuilder<Product> resource)
    {
        resource.Field(product => product.Name).Searchable().Orderable();
        resource.Field(product => product.Price).FormatAs("currency");
        resource.Field(product => product.IsActive).Filterable();
        resource.Permission("Admin.Products");
    }
}
```

Register all discovered resources:

```csharp
builder.Services.AddLaranetAdmin(options => options
    .DiscoverResources(typeof(Program).Assembly));
```

Auto-discovery is optional. Explicit registration remains the recommended approach
for most applications.

## Integration with ASP.NET Core Identity

For applications that already have users, the panel integrates with native
ASP.NET Core Identity (this is the "existing scheme" path; the standalone path
above needs none of this):

```csharp
builder.Services
    .AddDefaultIdentity<IdentityUser>(options =>
        options.SignIn.RequireConfirmedAccount = false)
    .AddEntityFrameworkStores<AdminDbContext>();

builder.Services.AddAuthorizationBuilder()
    .AddPolicy("Admin.Products", policy =>
        policy.RequireAuthenticatedUser()
              .RequireRole("Admin"));
```

The `IAdminAuthorization` implementation bridges to the native authorization
service:

```csharp
public sealed class IdentityAdminAuthorization : IAdminAuthorization
{
    private readonly IAuthorizationService _authorization;

    public IdentityAdminAuthorization(IAuthorizationService authorization)
    {
        _authorization = authorization;
    }

    public async Task<bool> AuthorizeAsync(
        ClaimsPrincipal principal,
        AdminResource resource,
        AdminOperation operation,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(resource.PermissionPolicy))
        {
            return principal.Identity?.IsAuthenticated == true;
        }

        var result = await _authorization.AuthorizeAsync(
            principal, resource.PermissionPolicy);

        return result.Succeeded;
    }
}
```

## Complete examples

### Product resource with all features

```csharp
public sealed class ProductAdminResource : AdminResource<Product>
{
    protected override void Configure(AdminResourceBuilder<Product> resource)
    {
        resource.Field(product => product.Id, "ID")
            .Orderable();

        resource.Field(product => product.Name)
            .Searchable()
            .Orderable()
            .Required()
            .MaxLength(100);

        resource.Field(product => product.Description)
            .AsTextArea(rows: 4);

        resource.Field(product => product.Price)
            .FormatAs("currency")
            .Min("0");

        resource.Field(product => product.IsActive)
            .AsCheckbox()
            .Filterable();

        resource.Field(product => product.CategoryId)
            .BelongsTo<Category, Guid>("Category", "Id", "Name");

        resource.Field(product => product.CreatedAt)
            .AsDate()
            .ReadOnly();

        resource.Field(product => product.UpdatedAt)
            .AsDateTime()
            .ReadOnly();

        resource.Filter(product => product.IsActive, "Active");
        resource.Filter(product => product.CategoryId, "Category");

        resource.Action("Activate", "Activate", MutatesData: true);
        resource.Action("Deactivate", "Deactivate", MutatesData: true);
        resource.Action("Delete", "Delete", MutatesData: true);

        resource.Permission("Admin.Products");
        resource.OrderBy(product => product.Name);
    }
}
```

### Category resource with delete validation

```csharp
public sealed class CategoryAdminResource : AdminResource<Category>
{
    protected override void Configure(AdminResourceBuilder<Category> resource)
    {
        resource.Field(category => category.Name).Searchable().Required();
        resource.Field(category => category.Description).AsTextArea();

        resource.Permission("Admin.Categories");

        resource.DeleteValidator(async (entity, cancellationToken) =>
        {
            // Check if any products reference this category
            // Return an error message if deletion should be blocked
            return null; // Allow deletion
        });
    }
}
```

### Multi-tenant resource

```csharp
public sealed class ProductAdminResource : AdminResource<Product>
{
    protected override void Configure(AdminResourceBuilder<Product> resource)
    {
        resource.Field(product => product.CompanyId).AsHidden();
        resource.Field(product => product.Name).Searchable().Required();

        resource.Permission("Admin.Products");
    }
}
```

## Current limits

- Only the Product sample is validated.
- Resource discovery is explicit.
- There is no automatic CRUD UI generator.
- There is no custom view engine or JavaScript component library.
- `Laranet.Admin`, `Laranet.Admin.AspNetCore`, and
  `Laranet.Admin.EntityFrameworkCore` are published but experimental.
- A real application must validate the contracts before the API is stabilized.

See [ADR-0012](../architecture/decisions/0012-admin-boundary-and-prototype.md) for
the boundary and [Version 3 Sprint 20](../roadmap/v3.md) for the admission status.
