using Laranet.AspNetCore.Extensions;
using Laranet.Data.Pagination;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Laranet.AspNetCore.Responses;

/// <summary>
/// Optional facade for building standardized HTTP responses from MVC controllers.
/// Native controller helpers (<c>Ok</c>, <c>NotFound</c>, <c>Problem</c>, ...) remain
/// available and are never modified.
/// </summary>
public static class LaranetResponse
{
    /// <summary>Returns HTTP 200 with a success envelope.</summary>
    /// <typeparam name="T">The payload type.</typeparam>
    /// <param name="data">The payload.</param>
    /// <param name="message">An optional message.</param>
    /// <returns>The action result.</returns>
    public static IActionResult Ok<T>(T? data = default, string? message = null) =>
        Envelope(true, StatusCodes.Status200OK, message, data).ToActionResult();

    /// <summary>Returns HTTP 201 with an optional <c>Location</c> header.</summary>
    /// <typeparam name="T">The payload type.</typeparam>
    /// <param name="data">The created resource.</param>
    /// <param name="message">An optional message.</param>
    /// <param name="location">An optional resource URI.</param>
    /// <returns>The action result.</returns>
    public static IActionResult Created<T>(
        T? data = default,
        string? message = null,
        string? location = null)
    {
        var envelope = Envelope(true, StatusCodes.Status201Created, message, data);

        return location is null
            ? envelope.ToActionResult()
            : new CreatedResult(location, envelope);
    }

    /// <summary>Returns HTTP 201 with a <c>Location</c> generated from an action.</summary>
    /// <typeparam name="T">The payload type.</typeparam>
    /// <param name="actionName">The action used to build the resource URI.</param>
    /// <param name="routeValues">The route values for the action.</param>
    /// <param name="data">The created resource.</param>
    /// <param name="message">An optional message.</param>
    /// <returns>The action result.</returns>
    public static IActionResult CreatedAtAction<T>(
        string actionName,
        object? routeValues,
        T? data = default,
        string? message = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(actionName);

        return new CreatedAtActionResult(
            actionName,
            controllerName: null,
            routeValues,
            Envelope(true, StatusCodes.Status201Created, message, data));
    }

    /// <summary>Returns HTTP 200 with a confirmation message and optional data.</summary>
    /// <param name="message">The confirmation message.</param>
    /// <param name="data">Optional data.</param>
    /// <returns>The action result.</returns>
    public static IActionResult Success(string? message = null, object? data = null) =>
        Envelope<object>(true, StatusCodes.Status200OK, message, data).ToActionResult();

    /// <summary>Returns HTTP 204 with no body.</summary>
    /// <returns>The action result.</returns>
    public static IActionResult NoContent() => new NoContentResult();

    /// <summary>Returns HTTP 404 with an error envelope.</summary>
    /// <param name="message">An optional message.</param>
    /// <returns>The action result.</returns>
    public static IActionResult NotFound(string? message = null) =>
        Envelope<object>(false, StatusCodes.Status404NotFound, message).ToActionResult();

    /// <summary>Returns a failure envelope with a caller-chosen status code.</summary>
    /// <param name="message">An optional message.</param>
    /// <param name="statusCode">The HTTP status code; defaults to 400.</param>
    /// <returns>The action result.</returns>
    public static IActionResult Fail(
        string? message = null,
        int statusCode = StatusCodes.Status400BadRequest) =>
        Envelope<object>(false, statusCode, message ?? "The request failed.").ToActionResult();

    /// <summary>Returns a validation failure envelope. Defaults to HTTP 422.</summary>
    /// <param name="errors">Field errors keyed by property name.</param>
    /// <param name="message">An optional message.</param>
    /// <param name="statusCode">The HTTP status code; defaults to 422.</param>
    /// <returns>The action result.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="errors"/> is <see langword="null"/>.</exception>
    public static IActionResult Validation(
        IDictionary<string, string[]> errors,
        string? message = null,
        int statusCode = StatusCodes.Status422UnprocessableEntity)
    {
        ArgumentNullException.ThrowIfNull(errors);

        return Envelope<object>(
            false,
            statusCode,
            message ?? "Validation failed.",
            errors: errors).ToActionResult();
    }

    /// <summary>Returns an envelope with a custom status code, such as HTTP 202.</summary>
    /// <typeparam name="T">The payload type.</typeparam>
    /// <param name="data">The payload.</param>
    /// <param name="statusCode">The HTTP status code.</param>
    /// <param name="message">An optional message.</param>
    /// <returns>The action result.</returns>
    public static IActionResult Create<T>(
        T? data = default,
        int statusCode = StatusCodes.Status202Accepted,
        string? message = null) =>
        Envelope(statusCode < 400, statusCode, message, data).ToActionResult();

    /// <summary>
    /// Returns a paged envelope with items in <c>data</c> and metadata in <c>meta</c>,
    /// also writing the native <c>X-*</c> pagination headers when a response is supplied.
    /// </summary>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="result">The paginated result.</param>
    /// <param name="response">The current HTTP response, when available.</param>
    /// <param name="message">An optional message.</param>
    /// <returns>The action result.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="result"/> is <see langword="null"/>.</exception>
    public static IActionResult Paged<T>(
        PagedResult<T> result,
        HttpResponse? response = null,
        string? message = null)
    {
        ArgumentNullException.ThrowIfNull(result);

        if (response is not null)
        {
            result.WritePaginationHeaders(response);
        }

        return PagedApiResponse<T>.From(result, message).ToActionResult();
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
