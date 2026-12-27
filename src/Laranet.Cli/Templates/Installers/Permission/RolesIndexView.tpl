@model IReadOnlyList<Microsoft.AspNetCore.Identity.IdentityRole>
@{
    ViewData["Title"] = "Roles";
    ViewData["ActiveNav"] = "roles";
}
<div class="card-header">
    <h1>Roles</h1>
    @await Html.PartialAsync("Components/_Badge", new UiBadge("Editable", "success"))
</div>

@if (TempData["Status"] is string status)
{
    @await Html.PartialAsync("Components/_Alert", new UiAlert(status, "success"))
}
@if (TempData["Error"] is string error)
{
    @await Html.PartialAsync("Components/_Alert", new UiAlert(error, "error"))
}

<section class="card" style="margin-bottom: 1.5rem;">
    <div class="card-header"><h2>New role</h2></div>
    <form action="/roles" method="post">
        @Html.AntiForgeryToken()
        @await Html.PartialAsync("Components/_Field", new UiField(
            "Name", "Role name", "text", null, "for example Administrator",
            Required: true, Autocomplete: "off"))
        @await Html.PartialAsync("Components/_Button", new UiButton("Create role", Type: "submit"))
    </form>
</section>

@if (Model.Count == 0)
{
    @await Html.PartialAsync("Components/_EmptyState", new UiEmptyState(
        "No roles yet", "Create the first role with the form above."))
}
else
{
    <div class="table-wrap">
        <table class="data-table">
            <thead>
                <tr><th>Name</th><th>Id</th><th><span class="sr-only">Actions</span></th></tr>
            </thead>
            <tbody>
                @foreach (var role in Model)
                {
                    <tr>
                        <td data-label="Name">@role.Name</td>
                        <td data-label="Id"><code>@role.Id</code></td>
                        <td data-label="Actions">
                            <div class="btn-row">
                                <a class="btn btn-outline btn-sm" href="/roles/@role.Id">Permissions</a>
                                <form action="/roles/@role.Id/delete" method="post"
                                      data-confirm="Delete role '@role.Name'?">
                                    @Html.AntiForgeryToken()
                                    <button type="submit" class="btn btn-outline btn-sm">Delete</button>
                                </form>
                            </div>
                        </td>
                    </tr>
                }
            </tbody>
        </table>
    </div>
}
