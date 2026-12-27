namespace {{RootNamespace}}.Services.Interfaces;

/// <summary>
/// Delivers a password reset link. The default implementation logs the link in
/// Development; <c>laranet install:mail</c> can replace it with an SMTP sender.
/// </summary>
public interface IResetLinkSender
{
    /// <summary>Sends <paramref name="resetLink"/> to <paramref name="email"/>.</summary>
    Task SendAsync(string email, string resetLink, CancellationToken cancellationToken = default);
}
