namespace {{RootNamespace}}.Common;

/// <summary>
/// Paging and sorting inputs shared by every list endpoint.
/// </summary>
/// <remarks>STUB — extend with the filters your listings actually need.</remarks>
public class PagedQuery
{
    /// <summary>The requested page, starting at 1.</summary>
    public int Page { get; set; } = 1;

    /// <summary>Items per page. Clamped by the endpoint.</summary>
    public int PageSize { get; set; } = 25;

    /// <summary>Free-text search term.</summary>
    public string? Search { get; set; }

    /// <summary>Property name to order by; validated against an allowlist.</summary>
    public string? SortBy { get; set; }

    /// <summary>Whether to sort descending.</summary>
    public bool SortDescending { get; set; }
}
