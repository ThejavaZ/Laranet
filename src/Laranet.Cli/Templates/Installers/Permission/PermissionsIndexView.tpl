@model PermissionsController.PermissionsModel
@{
    ViewData["Title"] = "Permissions";
    ViewData["ActiveNav"] = "permissions";
}
<div class="toolbar">
    <h1>Permissions <span class="badge badge-neutral">@Model.Items.Count</span></h1>
    <div class="toolbar-actions">
        <form action="/permissions" method="get">
            <input class="form-input" type="search" name="search" value="@Model.Search"
                   placeholder="Search permissions" aria-label="Search permissions" />
            @await Html.PartialAsync("Components/_Button", new UiButton("Search", Type: "submit", Variant: "secondary"))
        </form>
        <button type="button" class="btn btn-primary" data-dialog-open="new-permission">New permission</button>
    </div>
</div>

<dialog id="new-permission" class="dialog">
    <div class="dialog-card">
        <div class="card-header"><h2>New permission</h2>
            <button type="button" class="dialog-close btn btn-ghost btn-sm"
                    data-dialog-close="new-permission" aria-label="Close">&times;</button>
        </div>
        <form action="/permissions" method="post">
            @Html.AntiForgeryToken()
            @await Html.PartialAsync("Components/_Field", new UiField(
                "Name", "Permission name", "text", null, "users.view",
                Required: true, Autocomplete: "off"))
            @await Html.PartialAsync("Components/_Field", new UiField(
                "Description", "Description", "text", null, "Optional",
                Autocomplete: "off"))
            <div class="btn-row dialog-actions">
                <button type="button" class="btn btn-outline" data-dialog-close="new-permission">Cancel</button>
                <button type="submit" class="btn btn-primary">Create permission</button>
            </div>
        </form>
    </div>
</dialog>

@if (Model.Items.Count == 0)
{
    @await Html.PartialAsync("Components/_EmptyState", new UiEmptyState(
        string.IsNullOrWhiteSpace(Model.Search) ? "No permissions yet" : "No permissions found",
        string.IsNullOrWhiteSpace(Model.Search)
            ? "Create the first permission with the button above."
            : "Try a different search term.",
        string.IsNullOrWhiteSpace(Model.Search) ? null : "/permissions",
        string.IsNullOrWhiteSpace(Model.Search) ? null : "Clear search"))
}
else
{
    <div class="table-wrap">
        <table class="data-table">
            <thead>
                <tr><th>Name</th><th>Description</th><th><span class="sr-only">Actions</span></th></tr>
            </thead>
            <tbody>
                @foreach (var permission in Model.Items)
                {
                    <tr>
                        <td data-label="Name"><code>@permission.Name</code></td>
                        <td data-label="Description">@(permission.Description ?? "—")</td>
                        <td data-label="Actions">
                            <details class="row-menu">
                                <summary aria-label="Actions for @permission.Name">⋯</summary>
                                <div class="row-menu-panel">
                                    <a href="/permissions/@permission.Id/edit">Edit</a>
                                    <button type="button" data-dialog-open="delete-permission-@permission.Id">Delete</button>
                                </div>
                            </details>
                            <dialog id="delete-permission-@permission.Id" class="dialog">
                                <div class="dialog-card">
                                    <div class="card-header"><h2>Delete permission</h2></div>
                                    <p>Delete <strong>@permission.Name</strong> and its assignments? This cannot be undone.</p>
                                    <form action="/permissions/@permission.Id/delete" method="post">
                                        @Html.AntiForgeryToken()
                                        <div class="btn-row dialog-actions">
                                            <button type="button" class="btn btn-outline"
                                                    data-dialog-close="delete-permission-@permission.Id">Cancel</button>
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
}
