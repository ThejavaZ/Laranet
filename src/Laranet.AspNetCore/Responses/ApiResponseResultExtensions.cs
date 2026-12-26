using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Laranet.AspNetCore.Responses;

/// <summary>
/// Adapts <see cref="ApiResponse{T}"/> to native ASP.NET Core result types so the
/// envelope itself is not coupled to MVC controllers or Minimal APIs.
/// </summary>
public static class ApiResponseResultExtensions
{
    /// <summary>
    /// Converts an envelope into an <see cref="IActionResult"/> with the same status code.
    /// HTTP 204 always emits no body.
    /// </summary>
    /// <typeparam name="T">The payload type.</typeparam>
    /// <param name="response">The envelope.</param>
    /// <returns>The action result.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="response"/> is <see langword="null"/>.</exception>
    public static IActionResult ToActionResult<T>(this ApiResponse<T> response)
    {
        ArgumentNullException.ThrowIfNull(response);

        return response.Code == StatusCodes.Status204NoContent
            ? new NoContentResult()
            : new ObjectResult(response) { StatusCode = response.Code };
    }

    /// <summary>
    /// Converts an envelope into an <see cref="IResult"/> with the same status code.
    /// HTTP 204 always emits no body.
    /// </summary>
    /// <typeparam name="T">The payload type.</typeparam>
    /// <param name="response">The envelope.</param>
    /// <returns>The HTTP result.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="response"/> is <see langword="null"/>.</exception>
    public static IResult ToHttpResult<T>(this ApiResponse<T> response) =>
        CreateHttpResult(response);

    internal static IResult CreateHttpResult<T>(
        ApiResponse<T> response,
        string? location = null)
    {
        ArgumentNullException.ThrowIfNull(response);

        return response.Code == StatusCodes.Status204NoContent
            ? new NoContentHttpResult()
            : new EnvelopeHttpResult<T>(response) { Location = location };
    }

    private sealed class NoContentHttpResult : IResult
    {
        public Task ExecuteAsync(HttpContext httpContext)
        {
            ArgumentNullException.ThrowIfNull(httpContext);

            httpContext.Response.StatusCode = StatusCodes.Status204NoContent;

            return Task.CompletedTask;
        }
    }

    private sealed class EnvelopeHttpResult<T>(ApiResponse<T> response) : IResult
    {
        public string? Location { get; init; }

        public async Task ExecuteAsync(HttpContext httpContext)
        {
            ArgumentNullException.ThrowIfNull(httpContext);

            httpContext.Response.StatusCode = response.Code;

            if (Location is not null)
            {
                httpContext.Response.Headers.Location = Location;
            }

            await httpContext.Response.WriteAsJsonAsync(
                response,
                httpContext.RequestAborted);
        }
    }
}
