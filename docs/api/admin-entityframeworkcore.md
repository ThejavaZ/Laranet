# Admin Entity Framework Core API

`Laranet.Admin.EntityFrameworkCore` is the experimental EF Core adapter for
`Laranet.Admin`. It keeps the provider-neutral Admin contracts independent from EF
Core while providing a concrete data adapter.

## Installation

```bash
dotnet add package Laranet.Admin.EntityFrameworkCore
```

Register the adapter with the application's `DbContext`:

```csharp
builder.Services.AddScoped<IAdminDataAdapter, EfCoreAdminDataAdapter>();
```

The adapter supports provider-translatable search, filters, ordering, pagination,
mapping, CRUD, and convention-based soft delete. It also provides the persistent
Admin authentication integration used by the Admin sample.

This package is published in `0.4.15`, but remains experimental and should be
validated against the application's provider before production use.
