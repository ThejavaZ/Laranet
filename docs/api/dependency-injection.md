# Dependency Injection

`Laranet.DependencyInjection` adds opt-in convention-based registration on top of
`Microsoft.Extensions.DependencyInjection`. It does not replace the native container
or register anything in the `Laranet` core package.

## Installation

```bash
dotnet add package Laranet.DependencyInjection
```

## Registration

```csharp
builder.Services.AddLaranet();
```

The entry assembly is scanned for these conventions:

| Convention | Lifetime |
| --- | --- |
| `<Name>Repository : I<Name>Repository` | Scoped |
| `<Name>Service : I<Name>Service` | Scoped |

Use the options overload to select assemblies, disable scanners, or exclude a type:

```csharp
builder.Services.AddLaranet(options =>
{
    options.Assemblies = [typeof(Program).Assembly];
    options.ScanRepositories = true;
    options.ScanServices = true;
    options.Exclude<AdminSeeder>();
});
```

Explicit registrations win. Repeated calls are idempotent, ambiguous
implementations fail with an actionable exception, and types such as `DbContext`,
abstract classes, generic types, and FluentValidation validators are excluded.

This package targets .NET 10 and depends only on
`Microsoft.Extensions.DependencyInjection.Abstractions`.
