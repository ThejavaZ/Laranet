@model IReadOnlyList<Laranet.Permission.Entities.Permission>
@{
    ViewData["Title"] = "Permissions";
    ViewData["ActiveNav"] = "permissions";
}
<div class="card-header">
    <h1>Permissions</h1>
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
    <div class="card-header"><h2>New permission</h2></div>
    <form action="/permissions" method="post">
        @Html.AntiForgeryToken()
        @await Html.PartialAsync("Components/_Field", new UiField(
            "Name", "Permission name", "text", null, "students.view",
            Required: true, Autocomplete: "off"))
        @await Html.PartialAsync("Components/_Field", new UiField(
            "Description", "Description", "text", null, "Optional",
            Autocomplete: "off"))
        @await Html.PartialAsync("Components/_Button", new UiButton("Create permission", Type: "submit"))
    </form>
</section>

@if (Model.Count == 0)
{
    @await Html.PartialAsync("Components/_EmptyState", new UiEmptyState(
        "No permissions yet", "Create the first permission with the form above."))
}
else
{
    <div class="table-wrap">
        <table class="data-table">
            <thead>
                <tr><th>Name</th><th>Description</th><th><span class="sr-only">Actions</span></th></tr>
            </thead>
            <tbody>
                @foreach (var permission in Model)
                {
                    <tr>
                        <td data-label="Name"><code>@permission.Name</code></td>
                        <td data-label="Description">@(permission.Description ?? "—")</td>
                        <td data-label="Actions">
                            <div class="btn-row">
                                <a class="btn btn-outline btn-sm"
                                   href="/permissions/@permission.Id/edit">Edit</a>
                                <form action="/permissions/@permission.Id/delete" method="post"
                                      data-confirm="Delete permission '@permission.Name'?">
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
