@model PagedResult<User>
@{
    ViewData["Title"] = "Users";
    ViewData["ActiveNav"] = "users";
    var search = Context.Request.Query["search"].ToString();
    var sortBy = Context.Request.Query["sortBy"].ToString();
    var descending = bool.TryParse(Context.Request.Query["sortDescending"], out var parsed) && parsed;
    var pageSize = Model.PageSize;

    Func<string, string> sortUrl = column =>
    {
        var nextDescending = string.Equals(sortBy, column, StringComparison.OrdinalIgnoreCase) && !descending;
        var query = new List<string>();
        if (!string.IsNullOrWhiteSpace(search)) query.Add($"search={Uri.EscapeDataString(search)}");
        query.Add($"sortBy={Uri.EscapeDataString(column)}");
        query.Add($"sortDescending={nextDescending}");
        query.Add($"page=1");
        query.Add($"pageSize={pageSize}");

        return "/users?" + string.Join("&", query);
    };

    Func<int, string> pageUrl = target =>
    {
        var query = new List<string>();
        if (!string.IsNullOrWhiteSpace(search)) query.Add($"search={Uri.EscapeDataString(search)}");
        if (!string.IsNullOrWhiteSpace(sortBy)) query.Add($"sortBy={Uri.EscapeDataString(sortBy)}");
        query.Add($"sortDescending={descending}");
        query.Add($"page={target}");
        query.Add($"pageSize={pageSize}");

        return "/users?" + string.Join("&", query);
    };

    Func<string, string> sortIndicator = column =>
        string.Equals(sortBy, column, StringComparison.OrdinalIgnoreCase)
            ? (descending ? " ↓" : " ↑")
            : string.Empty;
}
<div class="card-header">
    <h1>Users</h1>
    @await Html.PartialAsync("Components/_Badge", new UiBadge($"{Model.TotalCount} total", "neutral"))
</div>

<div class="table-toolbar">
    <form asp-controller="Users" asp-action="Index" method="get">
        <input class="form-input" type="search" name="search" value="@search"
               placeholder="Search by email" aria-label="Search by email" />
        <input type="hidden" name="sortBy" value="@sortBy" />
        <input type="hidden" name="sortDescending" value="@descending" />
        @await Html.PartialAsync("Components/_Button", new UiButton("Search", Type: "submit", Variant: "secondary"))
    </form>
</div>

@if (TempData["Status"] is string status)
{
    @await Html.PartialAsync("Components/_Alert", new UiAlert(status, "success"))
}

@if (Model.Items.Count == 0)
{
    @await Html.PartialAsync("Components/_EmptyState", new UiEmptyState(
        "No users found",
        "Try a different search term or add the first user to your application."))
}
else
{
    <div class="table-wrap">
        <table class="data-table">
            <thead>
                <tr>
                    <th><a href="@sortUrl("Name")">Name @(sortIndicator("Name"))</a></th>
                    <th><a href="@sortUrl("Email")">Email @(sortIndicator("Email"))</a></th>
                    <th>Status</th>
                    <th>Created</th>
                </tr>
            </thead>
            <tbody>
                @foreach (var user in Model.Items)
                {
                    <tr>
                        <td data-label="Name">@(string.IsNullOrWhiteSpace(user.Name) ? "—" : user.Name)</td>
                        <td data-label="Email">@user.Email</td>
                        <td data-label="Status">
                            @await Html.PartialAsync("Components/_Badge", new UiBadge(
                                user.Status ? "Active" : "Inactive",
                                user.Status ? "success" : "warning"))
                        </td>
                        <td data-label="Created">@user.CreatedAt.ToString("yyyy-MM-dd")</td>
                    </tr>
                }
            </tbody>
        </table>
    </div>

    <nav class="pagination" aria-label="Users pagination">
        <span>Page @Model.Page of @Math.Max(1, Model.TotalPages) · @Model.TotalCount users</span>
        <div class="btn-row">
            @if (Model.HasPreviousPage)
            {
                @await Html.PartialAsync("Components/_Button", new UiButton(
                    "Previous", pageUrl(Model.Page - 1), "outline", Type: "button"))
            }
            @if (Model.HasNextPage)
            {
                @await Html.PartialAsync("Components/_Button", new UiButton(
                    "Next", pageUrl(Model.Page + 1), "outline", Type: "button"))
            }
        </div>
    </nav>
}
