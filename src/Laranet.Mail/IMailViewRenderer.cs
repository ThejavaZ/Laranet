namespace Laranet.Mail;

/// <summary>
/// Renders Razor mail views outside an HTTP request.
/// </summary>
public interface IMailViewRenderer
{
    /// <summary>
    /// Renders <paramref name="viewName"/> with <paramref name="model"/>.
    /// </summary>
    /// <param name="viewName">The view name, resolved under <c>Views/Mail/</c>.</param>
    /// <param name="model">The model exposed to the view.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>The rendered HTML.</returns>
    /// <exception cref="ArgumentException"><paramref name="viewName"/> is empty.</exception>
    /// <exception cref="InvalidOperationException">The view could not be found.</exception>
    Task<string> RenderAsync(
        string viewName,
        object? model = null,
        CancellationToken cancellationToken = default);
}
