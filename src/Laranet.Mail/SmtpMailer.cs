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
/// <param name="renderer">Optional Razor view renderer for mailables with <see cref="IMailable.ViewName"/>.</param>
public sealed class SmtpMailer(
    IOptions<MailOptions> options,
    IMailViewRenderer? renderer = null) : IMailer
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

        var htmlBody = mailable.HtmlBody;

        if (!string.IsNullOrWhiteSpace(mailable.ViewName))
        {
            if (renderer is null)
            {
                throw new InvalidOperationException(
                    $"Mail view '{mailable.ViewName}' requires IMailViewRenderer. " +
                    "Register MVC/Razor views and AddLaranetMail() before sending this mailable.");
            }

            htmlBody = await renderer.RenderAsync(
                mailable.ViewName,
                mailable.ViewModel ?? mailable,
                cancellationToken);
        }

        var message = new MimeMessage();
        message.From.Add(MailboxAddress.Parse(settings.From));
        message.To.AddRange(InternetAddressList.Parse(mailable.To));
        message.Subject = mailable.Subject;

        if (!string.IsNullOrWhiteSpace(htmlBody))
        {
            var builder = new BodyBuilder
            {
                TextBody = mailable.TextBody,
                HtmlBody = htmlBody,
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
