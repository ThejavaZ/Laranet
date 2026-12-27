namespace Laranet.Mail;

/// <summary>
/// Sends <see cref="IMailable"/> messages over SMTP. Register with
/// <c>AddLaranetMail</c> and inject via the native dependency injection container.
/// </summary>
public interface IMailer
{
    /// <summary>Sends <paramref name="mailable"/>.</summary>
    /// <param name="mailable">The message to send.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>A task that completes when the SMTP server accepts the message.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="mailable"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">SMTP settings are incomplete.</exception>
    Task SendAsync(IMailable mailable, CancellationToken cancellationToken = default);
}
