@model RolesController.RolePermissionsModel
@{
    ViewData["Title"] = $"Permissions — {Model.Role.Name}";
    ViewData["ActiveNav"] = "roles";
}
<div class="card-header">
    <h1>Permissions for @Model.Role.Name</h1>
    @await Html.PartialAsync("Components/_Badge", new UiBadge("Editable", "success"))
</div>

@if (TempData["Status"] is string status)
{
    @await Html.PartialAsync("Components/_Alert", new UiAlert(status, "success"))
}

<p><a href="/roles">← Back to roles</a></p>

@if (Model.All.Count == 0)
{
    @await Html.PartialAsync("Components/_EmptyState", new UiEmptyState(
        "No permissions registered",
        "Create permissions first, then assign them to this role.",
        "/permissions", "Open permissions"))
}
else
{
    <section class="card">
        <form action="/roles/@Model.Role.Id/permissions" method="post">
            @Html.AntiForgeryToken()
            @foreach (var permission in Model.All)
            {
                <div class="checkbox-row" style="margin-bottom: 0.6rem;">
                    <input type="checkbox" id="perm-@permission.Id" name="selected"
                           value="@permission.Name"
                           @(Model.Assigned.Contains(permission.Name) ? "checked" : null) />
                    <label for="perm-@permission.Id">
                        <code>@permission.Name</code>
                        @if (!string.IsNullOrEmpty(permission.Description))
                        {
                            <span class="form-hint" style="margin-left: 0.4rem;">@permission.Description</span>
                        }
                    </label>
                </div>
            }
            @await Html.PartialAsync("Components/_Button", new UiButton("Save permissions", Type: "submit"))
        </form>
    </section>
}
