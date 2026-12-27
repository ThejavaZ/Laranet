@model PagedResult<object>
<nav class="pagination" aria-label="Pagination">
    <span>Page @Model.Page of @Math.Max(1, Model.TotalPages) · @Model.TotalCount results</span>
    <div class="btn-row">
        @if (Model.HasPreviousPage)
        {
            <a class="btn btn-outline" href="?page=@(Model.Page - 1)">Previous</a>
        }
        @if (Model.HasNextPage)
        {
            <a class="btn btn-outline" href="?page=@(Model.Page + 1)">Next</a>
        }
    </div>
</nav>
