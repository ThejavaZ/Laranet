# Laranet.MultiTenancy

Optional tenant context, resolution, and tenant catalog contracts for Laranet
applications (ADR-0025). Single-tenant applications need none of this.

## Installation

```bash
dotnet add package Laranet.MultiTenancy
dotnet add package Laranet.MultiTenancy.EntityFrameworkCore
```

Or run `laranet install:multitenancy` on an existing project (Phase 3).

## Configuration

```json
{
  "MultiTenancy": {
    "TenantClaimType": "TenantId",
    "TenantPropertyName": "TenantId",
    "RequireTenant": false,
    "IdentityScope": "Shared"
  }
}
```

```csharp
builder.Services.AddLaranetMultiTenancy(builder.Configuration);

var app = builder.Build();
app.UseAuthentication();
app.UseMiddleware<TenantResolutionMiddleware>();
app.UseAuthorization();
```

By default the tenant id comes from the authenticated user's `TenantId` claim.
`X-Tenant` header resolution is opt-in through `HeaderTenantResolver` with an explicit
`AllowedTenants` allowlist; it is never enabled by default.

Inject `ITenantContext` in application services. For EF Core query-filter composition,
the package provides the singleton `ITenantContextAccessor` used by
`Laranet.MultiTenancy.EntityFrameworkCore`.

## License

Laranet is licensed under the [MIT License](https://github.com/TheJavaZ/Laranet/blob/main/LICENSE).
