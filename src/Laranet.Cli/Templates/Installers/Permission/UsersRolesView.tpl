@model UsersController.UserRolesModel
@{
    ViewData["Title"] = $"Roles — {Model.User.Email}";
    ViewData["ActiveNav"] = "users";
}
<div class="toolbar">
    <h1>Roles for @(string.IsNullOrWhiteSpace(Model.User.Name) ? Model.User.Email : Model.User.Name)</h1>
    <div class="toolbar-actions">
        @await Html.PartialAsync("Components/_Button", new UiButton("Back to users", Href: "/users", Variant: "outline"))
    </div>
</div>

@if (Model.All.Count == 0)
{
    @await Html.PartialAsync("Components/_EmptyState", new UiEmptyState(
        "No roles yet",
        "Create roles first, then assign them to this user.",
        "/roles", "Open roles"))
}
else
{
    <section class="card">
        <form action="/users/@Model.User.Id/roles" method="post">
            @Html.AntiForgeryToken()
            @foreach (var role in Model.All)
            {
                <div class="checkbox-row" style="margin-bottom: 0.6rem;">
                    <input type="checkbox" id="role-@role.Id" name="selected"
                           value="@role.Name"
                           @(Model.Assigned.Contains(role.Name ?? string.Empty) ? "checked" : null) />
                    <label for="role-@role.Id">@role.Name</label>
                </div>
            }
            <div class="btn-row">
                @await Html.PartialAsync("Components/_Button", new UiButton("Save roles", Type: "submit"))
                @await Html.PartialAsync("Components/_Button", new UiButton("Cancel", Href: "/users", Variant: "outline"))
            </div>
        </form>
    </section>
}
