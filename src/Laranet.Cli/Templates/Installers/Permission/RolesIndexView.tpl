@model RolesController.RolesModel
@{
    ViewData["Title"] = "Roles";
    ViewData["ActiveNav"] = "roles";
}
<div class="toolbar">
    <h1>Roles <span class="badge badge-neutral">@Model.Items.Count</span></h1>
    <div class="toolbar-actions">
        <form action="/roles" method="get">
            <input class="form-input" type="search" name="search" value="@Model.Search"
                   placeholder="Search roles" aria-label="Search roles" />
            @await Html.PartialAsync("Components/_Button", new UiButton("Search", Type: "submit", Variant: "secondary"))
        </form>
        <button type="button" class="btn btn-primary" data-dialog-open="new-role">New role</button>
    </div>
</div>

<dialog id="new-role" class="dialog">
    <div class="dialog-card">
        <div class="card-header"><h2>New role</h2>
            <button type="button" class="dialog-close btn btn-ghost btn-sm"
                    data-dialog-close="new-role" aria-label="Close">&times;</button>
        </div>
        <form action="/roles" method="post">
            @Html.AntiForgeryToken()
            @await Html.PartialAsync("Components/_Field", new UiField(
                "Name", "Role name", "text", null, "for example Administrator",
                Required: true, Autocomplete: "off"))
            <div class="btn-row dialog-actions">
                <button type="button" class="btn btn-outline" data-dialog-close="new-role">Cancel</button>
                <button type="submit" class="btn btn-primary">Create role</button>
            </div>
        </form>
    </div>
</dialog>

@if (Model.Items.Count == 0)
{
    @await Html.PartialAsync("Components/_EmptyState", new UiEmptyState(
        string.IsNullOrWhiteSpace(Model.Search) ? "No roles yet" : "No roles found",
        string.IsNullOrWhiteSpace(Model.Search)
            ? "Create the first role with the button above."
            : "Try a different search term.",
        string.IsNullOrWhiteSpace(Model.Search) ? null : "/roles",
        string.IsNullOrWhiteSpace(Model.Search) ? null : "Clear search"))
}
else
{
    <div class="table-wrap">
        <table class="data-table">
            <thead>
                <tr><th>Name</th><th><span class="sr-only">Actions</span></th></tr>
            </thead>
            <tbody>
                @foreach (var role in Model.Items)
                {
                    <tr>
                        <td data-label="Name">@role.Name</td>
                        <td data-label="Actions">
                            <details class="row-menu">
                                <summary aria-label="Actions for @role.Name">⋯</summary>
                                <div class="row-menu-panel">
                                    <a href="/roles/@role.Id">Permissions</a>
                                    <a href="/roles/@role.Id/edit">Edit</a>
                                    <button type="button" data-dialog-open="delete-role-@role.Id">Delete</button>
                                </div>
                            </details>
                            <dialog id="delete-role-@role.Id" class="dialog">
                                <div class="dialog-card">
                                    <div class="card-header"><h2>Delete role</h2></div>
                                    <p>Delete <strong>@role.Name</strong>? This cannot be undone.</p>
                                    <form action="/roles/@role.Id/delete" method="post">
                                        @Html.AntiForgeryToken()
                                        <div class="btn-row dialog-actions">
                                            <button type="button" class="btn btn-outline"
                                                    data-dialog-close="delete-role-@role.Id">Cancel</button>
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
