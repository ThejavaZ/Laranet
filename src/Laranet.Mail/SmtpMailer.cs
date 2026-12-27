using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;

namespace Laranet.Mail;

/// <summary>
/// MailKit-based <see cref="IMailer"/>. Configuration is validated only when a message
/// is sent, so applications that never send email still start normally.
/// </summary>
/// <param name="options">The configured SMTP options.</param>
public sealed class SmtpMailer(IOptions<MailOptions> options) : IMailer
{
    /// <inheritdoc />
    public async Task SendAsync(
        IMailable mailable,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(mailable);

        var settings = options.Value;

        if (string.IsNullOrWhiteSpace(settings.Host))
        {
            throw new InvalidOperationException(
                "SMTP host is not configured. Set Smtp:Host or call AddLaranetMail with MailOptions.");
        }

        if (string.IsNullOrWhiteSpace(mailable.To))
        {
            throw new InvalidOperationException("A mailable must specify at least one recipient.");
        }

        var message = new MimeMessage();
        message.From.Add(MailboxAddress.Parse(settings.From));
        message.To.AddRange(InternetAddressList.Parse(mailable.To));
        message.Subject = mailable.Subject;

        if (!string.IsNullOrWhiteSpace(mailable.HtmlBody))
        {
            var builder = new BodyBuilder
            {
                TextBody = mailable.TextBody,
                HtmlBody = mailable.HtmlBody,
            };
            message.Body = builder.ToMessageBody();
        }
        else
        {
            message.Body = new TextPart("plain") { Text = mailable.TextBody };
        }

        using var client = new SmtpClient();

        var socketOptions = settings.UseSsl
            ? SecureSocketOptions.SslOnConnect
            : SecureSocketOptions.None;

        await client.ConnectAsync(
            settings.Host,
            settings.Port,
            socketOptions,
            cancellationToken);

        if (!string.IsNullOrWhiteSpace(settings.Username))
        {
            await client.AuthenticateAsync(
                settings.Username,
                settings.Password ?? string.Empty,
                cancellationToken);
        }

        await client.SendAsync(new SendRequest(message), cancellationToken);
        await client.DisconnectAsync(true, cancellationToken);
    }
}
