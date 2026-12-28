@model TenantsController.TenantsModel
@{
    ViewData["Title"] = "Tenants";
    ViewData["ActiveNav"] = "tenants";
}
<div class="toolbar">
    <h1>Tenants <span class="badge badge-neutral">@Model.Items.Count</span></h1>
    <div class="toolbar-actions">
        <form action="/tenants" method="get">
            <input class="form-input" type="search" name="search" value="@Model.Search"
                   placeholder="Search tenants" aria-label="Search tenants" />
            @await Html.PartialAsync("Components/_Button", new UiButton("Search", Type: "submit", Variant: "secondary"))
        </form>
        <button type="button" class="btn btn-primary" data-dialog-open="new-tenant">New tenant</button>
    </div>
</div>

<dialog id="new-tenant" class="dialog">
    <div class="dialog-card">
        <div class="card-header"><h2>New tenant</h2>
            <button type="button" class="dialog-close btn btn-ghost btn-sm"
                    data-dialog-close="new-tenant" aria-label="Close">&times;</button>
        </div>
        <form action="/tenants" method="post">
            @Html.AntiForgeryToken()
            @await Html.PartialAsync("Components/_Field", new UiField(
                "Id", "Identifier", "text", null, "for example acme",
                Required: true, Autocomplete: "off"))
            @await Html.PartialAsync("Components/_Field", new UiField(
                "Name", "Name", "text", null, "for example Acme Corp",
                Required: true, Autocomplete: "off"))
            @await Html.PartialAsync("Components/_Field", new UiField(
                "Slug", "Slug", "text", null, "optional URL-safe slug",
                Autocomplete: "off"))
            <div class="btn-row dialog-actions">
                <button type="button" class="btn btn-outline" data-dialog-close="new-tenant">Cancel</button>
                <button type="submit" class="btn btn-primary">Create tenant</button>
            </div>
        </form>
    </div>
</dialog>

@if (Model.Items.Count == 0)
{
    @await Html.PartialAsync("Components/_EmptyState", new UiEmptyState(
        string.IsNullOrWhiteSpace(Model.Search) ? "No tenants yet" : "No tenants found",
        string.IsNullOrWhiteSpace(Model.Search)
            ? "Create the first tenant with the button above."
            : "Try a different search term.",
        string.IsNullOrWhiteSpace(Model.Search) ? null : "/tenants",
        string.IsNullOrWhiteSpace(Model.Search) ? null : "Clear search"))
}
else
{
    <div class="table-wrap">
        <table class="data-table">
            <thead>
                <tr><th>Identifier</th><th>Name</th><th>Slug</th><th>Active</th><th><span class="sr-only">Actions</span></th></tr>
            </thead>
            <tbody>
                @foreach (var tenant in Model.Items)
                {
                    <tr>
                        <td data-label="Identifier">@tenant.Id</td>
                        <td data-label="Name">@tenant.Name</td>
                        <td data-label="Slug">@tenant.Slug</td>
                        <td data-label="Active">
                            <span class="badge @(tenant.IsActive ? "badge-success" : "badge-neutral")">
                                @(tenant.IsActive ? "Active" : "Disabled")
                            </span>
                        </td>
                        <td data-label="Actions">
                            <details class="row-menu">
                                <summary aria-label="Actions for @tenant.Name">⋯</summary>
                                <div class="row-menu-panel">
                                    <a href="/tenants/@tenant.Id/edit">Edit</a>
                                    <button type="button" data-dialog-open="delete-tenant-@tenant.Id">Delete</button>
                                </div>
                            </details>
                            <dialog id="delete-tenant-@tenant.Id" class="dialog">
                                <div class="dialog-card">
                                    <div class="card-header"><h2>Delete tenant</h2></div>
                                    <p>Delete <strong>@tenant.Name</strong>? This cannot be undone.</p>
                                    <form action="/tenants/@tenant.Id/delete" method="post">
                                        @Html.AntiForgeryToken()
                                        <div class="btn-row dialog-actions">
                                            <button type="button" class="btn btn-outline"
                                                    data-dialog-close="delete-tenant-@tenant.Id">Cancel</button>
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
