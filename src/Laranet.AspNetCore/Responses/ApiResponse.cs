using Laranet.Data.Pagination;
using Microsoft.AspNetCore.Http;

namespace Laranet.AspNetCore.Responses;

/// <summary>
/// Optional standardized HTTP response envelope. <see cref="Code"/> always matches the
/// HTTP status code emitted by the ASP.NET Core result.
/// </summary>
/// <typeparam name="T">The type of the response payload.</typeparam>
public class ApiResponse<T>
{
    /// <summary>Whether the request succeeded.</summary>
    public bool Success { get; init; }

    /// <summary>The HTTP status code of the response.</summary>
    public int Code { get; init; }

    /// <summary>Optional human-readable message.</summary>
    public string? Message { get; init; }

    /// <summary>The response payload, or <see langword="null"/>.</summary>
    public T? Data { get; init; }

    /// <summary>Additional metadata, such as pagination details.</summary>
    public object? Meta { get; init; }

    /// <summary>Validation or field errors, when applicable.</summary>
    public IDictionary<string, string[]>? Errors { get; init; }
}

/// <summary>Pagination metadata placed in the <c>meta</c> field of a paged response.</summary>
public sealed class PagedResponseMeta
{
    /// <summary>The current page number.</summary>
    public int Page { get; init; }

    /// <summary>The effective page size.</summary>
    public int PageSize { get; init; }

    /// <summary>The total number of items across all pages.</summary>
    public int TotalCount { get; init; }

    /// <summary>The total number of available pages.</summary>
    public int TotalPages { get; init; }

    /// <summary>Whether a previous page exists.</summary>
    public bool HasPreviousPage { get; init; }

    /// <summary>Whether a next page exists.</summary>
    public bool HasNextPage { get; init; }

    /// <summary>
    /// Builds metadata from <paramref name="result"/> without duplicating pagination logic.
    /// </summary>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="result">The paginated result.</param>
    /// <returns>The response metadata.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="result"/> is <see langword="null"/>.</exception>
    public static PagedResponseMeta From<T>(PagedResult<T> result)
    {
        ArgumentNullException.ThrowIfNull(result);

        return new PagedResponseMeta
        {
            Page = result.Page,
            PageSize = result.PageSize,
            TotalCount = result.TotalCount,
            TotalPages = result.TotalPages,
            HasPreviousPage = result.HasPreviousPage,
            HasNextPage = result.HasNextPage,
        };
    }
}

/// <summary>
/// Standardized envelope for a paginated collection: items in <c>data</c> and paging
/// details in <c>meta</c>. <see cref="PagedResult{T}"/> remains the only pagination
/// result type; this class only projects its shape onto the HTTP contract.
/// </summary>
/// <typeparam name="T">The type of each item.</typeparam>
public sealed class PagedApiResponse<T> : ApiResponse<IReadOnlyList<T>>
{
    /// <summary>
    /// Creates a paged response from <paramref name="result"/>.
    /// </summary>
    /// <param name="result">The paginated result.</param>
    /// <param name="message">An optional message.</param>
    /// <param name="statusCode">The HTTP status code; defaults to 200.</param>
    /// <returns>The standardized envelope.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="result"/> is <see langword="null"/>.</exception>
    public static PagedApiResponse<T> From(
        PagedResult<T> result,
        string? message = null,
        int statusCode = StatusCodes.Status200OK)
    {
        ArgumentNullException.ThrowIfNull(result);

        return new PagedApiResponse<T>
        {
            Success = statusCode < 400,
            Code = statusCode,
            Message = message,
            Data = result.Items,
            Meta = PagedResponseMeta.From(result),
        };
    }
}
