# Admin ASP.NET Core API

`Laranet.Admin.AspNetCore` is the experimental Razor Pages integration for
`Laranet.Admin`. It provides conventional `/admin/{resource}` pages for listing,
searching, pagination, creation, editing, and deletion.

## Installation

```bash
dotnet add package Laranet.Admin.AspNetCore
```

Register the integration with the native application services:

```csharp
builder.Services.AddLaranetAdmin();
builder.Services.AddRazorPages();

app.MapRazorPages();
```

Applications provide an `IAdminDataAdapter`, register resources, and configure their
own authentication and authorization. Optional development authentication is available
through `AddLaranetAdminAuthentication`; production applications should provide a
persistent `IAdminUserStore`.

Additional extension points include `IAdminAuditSink`,
`IAdminPasswordResetSender`, and `UseLaranetAdminSecurityHeaders`.

This package is published in `0.4.14`, but remains experimental.
