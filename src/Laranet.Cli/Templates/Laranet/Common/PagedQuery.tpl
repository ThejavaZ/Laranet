using System.ComponentModel.DataAnnotations;

namespace {{RootNamespace}}.Common;

/// <summary>
/// Paging, search and sorting inputs shared by list endpoints.
/// </summary>
/// <remarks>
/// Bound natively with <c>[FromQuery]</c>. Invalid page numbers are rejected by
/// <c>[ApiController]</c> validation before the action runs.
/// </remarks>
public class PagedQuery
{
    /// <summary>The maximum page size an endpoint accepts.</summary>
    public const int MaxPageSize = 100;

    /// <summary>The requested page, starting at 1.</summary>
    [Range(1, int.MaxValue)]
    public int Page { get; set; } = 1;

    /// <summary>Items per page, clamped to <see cref="MaxPageSize"/>.</summary>
    [Range(1, MaxPageSize)]
    public int PageSize { get; set; } = 25;

    /// <summary>Free-text search term.</summary>
    public string? Search { get; set; }

    /// <summary>Property name to order by; validated against an allowlist.</summary>
    public string? SortBy { get; set; }

    /// <summary>Whether to sort descending.</summary>
    public bool SortDescending { get; set; }
}
