@model Laranet.Data.Pagination.PagedResult<User>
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
        query.Add("page=1");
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
<div class="toolbar">
    <h1>Users</h1>
    <div class="toolbar-actions">
        <form asp-controller="Users" asp-action="Index" method="get">
            <input class="form-input" type="search" name="search" value="@search"
                   placeholder="Search by email" aria-label="Search users" />
            <input type="hidden" name="sortBy" value="@sortBy" />
            <input type="hidden" name="sortDescending" value="@descending" />
            @await Html.PartialAsync("Components/_Button", new UiButton("Search", Type: "submit", Variant: "secondary"))
        </form>
        @await Html.PartialAsync("Components/_Button", new UiButton("New user", Href: "/users/create", Variant: "primary"))
    </div>
</div>

@if (Model.Items.Count == 0)
{
    @await Html.PartialAsync("Components/_EmptyState", new UiEmptyState(
        "No users found",
        string.IsNullOrWhiteSpace(search)
            ? "Create the first user with the button above."
            : "Try a different search term.",
        string.IsNullOrWhiteSpace(search) ? "/users/create" : null,
        string.IsNullOrWhiteSpace(search) ? "New user" : null))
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
                    <th><span class="sr-only">Actions</span></th>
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
                        <td data-label="Actions">
                            <div class="btn-row">
                                <details class="row-menu">
                                    <summary aria-label="More actions">⋯</summary>
                                    <div class="row-menu-panel">
                                        <a href="/users/@user.Id/roles">Roles</a>
                                        <a href="/users/@user.Id/edit">Edit</a>
                                        <button type="button" data-dialog-open="delete-user-@user.Id">Delete</button>
                                    </div>
                                </details>
                            </div>
                            <dialog id="delete-user-@user.Id" class="dialog">
                                <div class="dialog-card">
                                    <div class="card-header"><h2>Delete user</h2></div>
                                    <p>Delete <strong>@user.Email</strong>? This cannot be undone.</p>
                                    <form action="/users/@user.Id/delete" method="post">
                                        @Html.AntiForgeryToken()
                                        <div class="btn-row dialog-actions">
                                            <button type="button" class="btn btn-outline"
                                                    data-dialog-close="delete-user-@user.Id">Cancel</button>
                                            <button type="submit" class="btn btn-primary">Delete</button>
                                        </div>
                                    </form>
                                </div>
                            </dialog>
                        </td>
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
