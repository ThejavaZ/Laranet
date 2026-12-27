namespace Laranet.Mail;

/// <summary>
/// Describes an email message that can be sent through <see cref="IMailer"/>.
/// Implemented by classes generated with <c>laranet make:mail</c>.
/// </summary>
public interface IMailable
{
    /// <summary>The single recipient or comma-separated recipients.</summary>
    string To { get; }

    /// <summary>The email subject.</summary>
    string Subject { get; }

    /// <summary>The plain-text body.</summary>
    string TextBody { get; }

    /// <summary>An optional HTML body; when present, a multipart/alternative message is sent.</summary>
    string? HtmlBody { get; }

    /// <summary>
    /// Optional name of a Razor view under <c>Views/Mail/</c>. When set,
    /// <see cref="IMailer"/> renders it to produce the HTML body.
    /// </summary>
    string? ViewName => null;

    /// <summary>
    /// Optional model passed to the Razor view. Defaults to the mailable itself.
    /// </summary>
    object? ViewModel => null;
}
