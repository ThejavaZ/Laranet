# Admin API

`Laranet.Admin` contains the experimental, provider-neutral contracts for an optional
administrative surface. It defines metadata and adapter boundaries without depending
on ASP.NET Core, EF Core, Razor, or an authentication system.

## Installation

```bash
dotnet add package Laranet.Admin
```

The main extension points are:

- `AdminResource`
- `AdminResourceBuilder`
- `AdminMetadata`
- `IAdminDataAdapter`
- `IAdminResourceRegistry`
- `AdminOperation`

Applications register resources and provide an adapter implementation. The prototype
is demonstrated by `Laranet.Samples.Admin`.

This package is published in `0.4.15`, but its API remains experimental and is not a
stable release contract.
