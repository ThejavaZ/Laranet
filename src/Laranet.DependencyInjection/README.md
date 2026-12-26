# Laranet.DependencyInjection

Optional convention-based service registration for Laranet applications, built on
`Microsoft.Extensions.DependencyInjection`. It does not replace the native container,
own the application lifecycle, or register anything in `Laranet` Core (ADR-0005,
ADR-0020).

## Installation

```bash
dotnet add package Laranet.DependencyInjection
```

## Usage

```csharp
builder.Services.AddLaranet();
```

By default, the entry assembly is scanned for:

| Convention | Lifetime |
| --- | --- |
| `<Name>Repository : I<Name>Repository` | Scoped |
| `<Name>Service : I<Name>Service` | Scoped |

Nothing else is registered: `DbContext` types must use `AddDbContext<T>`, validators
belong to `AddLaranetValidation`, and non-convention utilities stay explicit.

### Explicit assemblies and options

```csharp
builder.Services.AddLaranet(options =>
{
    options.Assemblies = [typeof(Program).Assembly];
    options.ScanRepositories = true;
    options.ScanServices = true;
    options.Exclude<AdminSeeder>();
});
```

`AddLaranet(params Assembly[])` is a shorthand for passing assemblies directly.

## Safety rules

- Registration uses `TryAddEnumerable`: an explicit registration in
  `IServiceCollection` always wins, and repeated calls never duplicate entries.
- Two concrete implementations of one contract fail with an actionable
  `InvalidOperationException` unless `AllowMultipleImplementations = true` or one is
  excluded / explicitly registered.
- A contract already registered as Singleton fails fast when a convention Scoped
  implementation is found, preventing a captive `DbContext` dependency.
- Abstract, generic, nested, compiler-generated, `DbContext`, and FluentValidation
  validator types are never scanned.

## Requirements

- .NET 10
- `Microsoft.Extensions.DependencyInjection.Abstractions`

## License

Laranet is licensed under the [MIT License](https://github.com/TheJavaZ/Laranet/blob/main/LICENSE).
