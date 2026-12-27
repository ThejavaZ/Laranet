@model Laranet.Permission.IdentityInspectionSnapshot
@inject Microsoft.AspNetCore.Hosting.IWebHostEnvironment HostEnvironment
@{
    ViewData["Title"] = "Permissions";
    ViewData["ActiveNav"] = "permissions";
}
<div class="card-header">
    <h1>Permissions</h1>
</div>
@if (Model is null && HostEnvironment.IsDevelopment())
{
    @await Html.PartialAsync("Components/_Alert", new UiAlert(
        "The optional permission integration is not installed. Run laranet install:permission to activate this catalog.",
        "info"))
}
else if (Model is null)
{
    @await Html.PartialAsync("Components/_EmptyState", new UiEmptyState(
        "No permissions yet", "Permissions will appear here once they are registered."))
}
else if (Model.Permissions.Count == 0)
{
    @await Html.PartialAsync("Components/_EmptyState", new UiEmptyState(
        "No permissions registered", "The permission catalog is installed but contains no entries."))
}
else
{
    <div class="table-wrap">
        <table class="data-table">
            <thead><tr><th>Name</th><th>Description</th></tr></thead>
            <tbody>
                @foreach (var permission in Model.Permissions)
                {
                    <tr>
                        <td data-label="Name">@permission.Name</td>
                        <td data-label="Description">@(permission.Description ?? "—")</td>
                    </tr>
                }
            </tbody>
        </table>
    </div>
}
