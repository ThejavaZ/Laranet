using Laranet.AspNetCore.Extensions;
using Laranet.Data.Pagination;
using Microsoft.AspNetCore.Http;

namespace Laranet.AspNetCore.Responses;

/// <summary>
/// Optional facade for building standardized HTTP responses from Minimal API endpoints.
/// Native <see cref="Results"/> helpers remain available and are never modified.
/// </summary>
public static class LaranetResults
{
    /// <summary>Returns HTTP 200 with a success envelope.</summary>
    /// <typeparam name="T">The payload type.</typeparam>
    /// <param name="data">The payload.</param>
    /// <param name="message">An optional message.</param>
    /// <returns>The HTTP result.</returns>
    public static IResult Ok<T>(T? data = default, string? message = null) =>
        Envelope(true, StatusCodes.Status200OK, message, data).ToHttpResult();

    /// <summary>Returns HTTP 201 with an optional <c>Location</c> header.</summary>
    /// <typeparam name="T">The payload type.</typeparam>
    /// <param name="data">The created resource.</param>
    /// <param name="location">An optional resource URI.</param>
    /// <param name="message">An optional message.</param>
    /// <returns>The HTTP result.</returns>
    public static IResult Created<T>(
        T? data = default,
        string? location = null,
        string? message = null) =>
        ApiResponseResultExtensions.CreateHttpResult(
            Envelope(true, StatusCodes.Status201Created, message, data),
            location);

    /// <summary>Returns HTTP 200 with a confirmation message and optional data.</summary>
    /// <param name="message">The confirmation message.</param>
    /// <param name="data">Optional data.</param>
    /// <returns>The HTTP result.</returns>
    public static IResult Success(string? message = null, object? data = null) =>
        Envelope<object>(true, StatusCodes.Status200OK, message, data).ToHttpResult();

    /// <summary>Returns HTTP 204 with no body.</summary>
    /// <returns>The HTTP result.</returns>
    public static IResult NoContent() => Results.NoContent();

    /// <summary>Returns HTTP 404 with an error envelope.</summary>
    /// <param name="message">An optional message.</param>
    /// <returns>The HTTP result.</returns>
    public static IResult NotFound(string? message = null) =>
        Envelope<object>(false, StatusCodes.Status404NotFound, message).ToHttpResult();

    /// <summary>Returns a failure envelope with a caller-chosen status code.</summary>
    /// <param name="message">An optional message.</param>
    /// <param name="statusCode">The HTTP status code; defaults to 400.</param>
    /// <returns>The HTTP result.</returns>
    public static IResult Fail(
        string? message = null,
        int statusCode = StatusCodes.Status400BadRequest) =>
        Envelope<object>(false, statusCode, message ?? "The request failed.").ToHttpResult();

    /// <summary>Returns a validation failure envelope. Defaults to HTTP 422.</summary>
    /// <param name="errors">Field errors keyed by property name.</param>
    /// <param name="message">An optional message.</param>
    /// <param name="statusCode">The HTTP status code; defaults to 422.</param>
    /// <returns>The HTTP result.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="errors"/> is <see langword="null"/>.</exception>
    public static IResult Validation(
        IDictionary<string, string[]> errors,
        string? message = null,
        int statusCode = StatusCodes.Status422UnprocessableEntity)
    {
        ArgumentNullException.ThrowIfNull(errors);

        return Envelope<object>(
            false,
            statusCode,
            message ?? "Validation failed.",
            errors: errors).ToHttpResult();
    }

    /// <summary>Returns an envelope with a custom status code, such as HTTP 202.</summary>
    /// <typeparam name="T">The payload type.</typeparam>
    /// <param name="data">The payload.</param>
    /// <param name="statusCode">The HTTP status code.</param>
    /// <param name="message">An optional message.</param>
    /// <returns>The HTTP result.</returns>
    public static IResult Create<T>(
        T? data = default,
        int statusCode = StatusCodes.Status202Accepted,
        string? message = null) =>
        Envelope(statusCode < 400, statusCode, message, data).ToHttpResult();

    /// <summary>
    /// Returns a paged envelope with items in <c>data</c> and metadata in <c>meta</c>,
    /// also writing the native <c>X-*</c> pagination headers when an HTTP context is supplied.
    /// </summary>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="result">The paginated result.</param>
    /// <param name="httpContext">The current HTTP context, when available.</param>
    /// <param name="message">An optional message.</param>
    /// <returns>The HTTP result.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="result"/> is <see langword="null"/>.</exception>
    public static IResult Paged<T>(
        PagedResult<T> result,
        HttpContext? httpContext = null,
        string? message = null)
    {
        ArgumentNullException.ThrowIfNull(result);

        if (httpContext is not null)
        {
            result.WritePaginationHeaders(httpContext.Response);
        }

        return PagedApiResponse<T>.From(result, message).ToHttpResult();
    }

    private static ApiResponse<T> Envelope<T>(
        bool success,
        int code,
        string? message,
        T? data = default,
        IDictionary<string, string[]>? errors = null) =>
        new()
        {
            Success = success,
            Code = code,
            Message = message,
            Data = data,
            Errors = errors,
        };
}
