namespace Laranet.Mail;

/// <summary>
/// SMTP settings bound from the <c>Smtp</c> configuration section. Defaults match
/// Mailpit in the generated development Compose stack.
/// </summary>
public sealed class MailOptions
{
    /// <summary>The configuration section name.</summary>
    public const string SectionName = "Smtp";

    /// <summary>SMTP server host.</summary>
    public string Host { get; set; } = "localhost";

    /// <summary>SMTP server port.</summary>
    public int Port { get; set; } = 1025;

    /// <summary>Default sender address.</summary>
    public string From { get; set; } = "no-reply@localhost";

    /// <summary>Whether to use SSL on connect.</summary>
    public bool UseSsl { get; set; }

    /// <summary>Optional SMTP username.</summary>
    public string? Username { get; set; }

    /// <summary>Optional SMTP password.</summary>
    public string? Password { get; set; }
}
