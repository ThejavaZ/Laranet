# Laranet.Mail

Optional Mailable and SMTP email integration for Laranet applications, built on MailKit
and ready for Mailpit in development (ADR-0024).

## Installation

```bash
dotnet add package Laranet.Mail
```

Or run `laranet install:mail` in an existing project to install the package and
configure the `Smtp` section automatically.

## Configuration

```json
{
  "Smtp": {
    "Host": "localhost",
    "Port": 1025,
    "From": "no-reply@MyApp.local"
  }
}
```

The defaults match Mailpit (`localhost:1025`) from the generated `docker-compose.yml`.
In the containerized app service, Compose sets `Smtp__Host=mailpit`. SMTP settings are
validated only when an email is sent, never at startup.

```csharp
builder.Services.AddLaranetMail(builder.Configuration);
```

## Usage

`laranet make:mail WelcomeMail --fields "Name:string,Link:string"` generates an
editable `IMailable` in `App/Mail/WelcomeMail.cs`. Inject `IMailer` through native DI:

```csharp
public sealed class WelcomeController(IMailer mailer) : ControllerBase
{
    public async Task<IActionResult> Send(CancellationToken cancellationToken)
    {
        await mailer.SendAsync(
            new WelcomeMail("user@example.com", "Javier", "/welcome"),
            cancellationToken);

        return Ok();
    }
}
```

Generated messages provide `TextBody` and an optional `HtmlBody` (multipart/alternative).

## Razor views

`laranet make:mail Welcome --fields "Name:string,Link:string" --view` also generates
`Views/Mail/Welcome.cshtml` and wires `ViewName => "Welcome"` on the mailable. The
HTML body is rendered with native ASP.NET Core Razor (`IRazorViewEngine`) through
`IMailViewRenderer` when the message is sent; `AddControllersWithViews()` or
`AddRazorPages()` must be registered in `Program.cs` (already present in the flagship
template). Rendering creates a fresh DI scope and does not rely on an HTTP request.

## Requirements

- .NET 10
- `MailKit`

## License

Laranet is licensed under the [MIT License](https://github.com/TheJavaZ/Laranet/blob/main/LICENSE).
