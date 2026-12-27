@model RolesController.RolePermissionsModel
@{
    ViewData["Title"] = $"Permissions — {Model.Role.Name}";
    ViewData["ActiveNav"] = "roles";
    var groups = Model.All
        .GroupBy(permission =>
            permission.Name.Contains('.')
                ? permission.Name[..permission.Name.IndexOf('.')]
                : "other")
        .OrderBy(group => group.Key, StringComparer.OrdinalIgnoreCase)
        .ToList();
}
<div class="toolbar">
    <h1>Permissions for @Model.Role.Name</h1>
    <div class="toolbar-actions">
        @await Html.PartialAsync("Components/_Button", new UiButton("Back to roles", Href: "/roles", Variant: "outline"))
    </div>
</div>

@if (Model.All.Count == 0)
{
    @await Html.PartialAsync("Components/_EmptyState", new UiEmptyState(
        "No permissions registered",
        "Create permissions first, then assign them to this role.",
        "/permissions", "Open permissions"))
}
else
{
    <form action="/roles/@Model.Role.Id/permissions" method="post">
        @Html.AntiForgeryToken()
        <div class="toolbar">
            <input class="form-input" type="search" data-permission-search
                   placeholder="Filter permissions" aria-label="Filter permissions" />
            @await Html.PartialAsync("Components/_Button", new UiButton("Save permissions", Type: "submit"))
        </div>

        @foreach (var group in groups)
        {
            <section class="matrix-group" data-matrix-group>
                <div class="matrix-group-header">
                    <h3>@group.Key</h3>
                    <label class="checkbox-row">
                        <input type="checkbox" data-check-all />
                        <span>Select all</span>
                    </label>
                </div>
                <div class="matrix-items">
                    @foreach (var permission in group)
                    {
                        <label class="checkbox-row" data-permission>
                            <input type="checkbox" name="selected" value="@permission.Name"
                                   @(Model.Assigned.Contains(permission.Name) ? "checked" : null) />
                            <span>
                                <code>@permission.Name</code>
                                @if (!string.IsNullOrEmpty(permission.Description))
                                {
                                    <span class="form-hint" style="display: block;">@permission.Description</span>
                                }
                            </span>
                        </label>
                    }
                </div>
            </section>
        }
    </form>
}
