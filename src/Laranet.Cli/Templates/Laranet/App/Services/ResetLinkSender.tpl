using {{RootNamespace}}.Services.Interfaces;

namespace {{RootNamespace}}.Services;

/// <summary>
/// Default reset-link delivery: logs the link only in Development and never sends
/// email. Install <c>Laranet.Mail</c> with <c>laranet install:mail</c> to deliver it
/// through <c>IMailer</c>.
/// </summary>
public sealed class ResetLinkSender(
    ILogger<ResetLinkSender> logger,
    IWebHostEnvironment environment) : IResetLinkSender
{
    /// <inheritdoc />
    public Task SendAsync(
        string email,
        string resetLink,
        CancellationToken cancellationToken = default)
    {
        if (environment.IsDevelopment())
        {
            logger.LogInformation(
                "Password reset link for {Email}: {ResetLink}",
                email,
                resetLink);
        }

        return Task.CompletedTask;
    }
}
