using Laranet.Data.Pagination;
using Microsoft.AspNetCore.Mvc;

namespace Laranet.AspNetCore.Responses;

/// <summary>
/// Optional base controller offering thin helpers that delegate to
/// <see cref="LaranetResponse"/>. Inheriting from it is never required and adds no CRUD
/// behaviour; helper names avoid hiding native <see cref="ControllerBase"/> members.
/// </summary>
public abstract class LaranetControllerBase : ControllerBase
{
    /// <summary>Returns a success envelope with a message and optional data.</summary>
    /// <param name="message">The confirmation message.</param>
    /// <param name="data">Optional data.</param>
    /// <returns>The action result.</returns>
    protected IActionResult Success(string? message = null, object? data = null) =>
        LaranetResponse.Success(message, data);

    /// <summary>Returns HTTP 200 with a success envelope.</summary>
    /// <typeparam name="T">The payload type.</typeparam>
    /// <param name="data">The payload.</param>
    /// <param name="message">An optional message.</param>
    /// <returns>The action result.</returns>
    protected IActionResult OkResponse<T>(T data, string? message = null) =>
        LaranetResponse.Ok(data, message);

    /// <summary>Returns HTTP 201 with a success envelope.</summary>
    /// <typeparam name="T">The payload type.</typeparam>
    /// <param name="data">The created resource.</param>
    /// <param name="message">An optional message.</param>
    /// <param name="location">An optional resource URI.</param>
    /// <returns>The action result.</returns>
    protected IActionResult CreatedResponse<T>(
        T data,
        string? message = null,
        string? location = null) =>
        LaranetResponse.Created(data, message, location);

    /// <summary>Returns HTTP 404 with an error envelope.</summary>
    /// <param name="message">An optional message.</param>
    /// <returns>The action result.</returns>
    protected IActionResult NotFoundResponse(string? message = null) =>
        LaranetResponse.NotFound(message);

    /// <summary>Returns a validation failure envelope.</summary>
    /// <param name="errors">Field errors keyed by property name.</param>
    /// <param name="message">An optional message.</param>
    /// <returns>The action result.</returns>
    protected IActionResult ValidationErrorResponse(
        IDictionary<string, string[]> errors,
        string? message = null) =>
        LaranetResponse.Validation(errors, message);

    /// <summary>Returns HTTP 204 with no body.</summary>
    /// <returns>The action result.</returns>
    protected IActionResult NoContentResponse() => LaranetResponse.NoContent();

    /// <summary>Returns a paged envelope and writes the pagination headers.</summary>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="result">The paginated result.</param>
    /// <param name="message">An optional message.</param>
    /// <returns>The action result.</returns>
    protected IActionResult PagedResponse<T>(PagedResult<T> result, string? message = null) =>
        LaranetResponse.Paged(result, Response, message);
}
