@model IReadOnlyList<Microsoft.AspNetCore.Identity.IdentityRole>
@{
    ViewData["Title"] = "Roles";
    ViewData["ActiveNav"] = "roles";
}
<div class="card-header">
    <h1>Roles</h1>
</div>
@inject Microsoft.AspNetCore.Hosting.IWebHostEnvironment HostEnvironment
@if (HostEnvironment.IsDevelopment())
{
    <p>Identity roles are displayed here for discovery. Run
    <code>laranet install:permission --endpoints</code> to replace this screen with an
    editable CRUD flow.</p>
}
@if (Model.Count == 0)
{
    @await Html.PartialAsync("Components/_EmptyState", new UiEmptyState(
        "No roles yet", "Create roles through Identity or your administration module."))
}
else
{
    <div class="table-wrap">
        <table class="data-table">
            <thead><tr><th>Name</th><th>Id</th></tr></thead>
            <tbody>
                @foreach (var role in Model)
                {
                    <tr>
                        <td data-label="Name">@role.Name</td>
                        <td data-label="Id"><code>@role.Id</code></td>
                    </tr>
                }
            </tbody>
        </table>
    </div>
}
