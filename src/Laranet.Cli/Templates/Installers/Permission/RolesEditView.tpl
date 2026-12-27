@model RolesController.RoleForm
@{
    var roleId = (string)ViewData["RoleId"]!;
    ViewData["Title"] = $"Edit {Model.Name}";
    ViewData["ActiveNav"] = "roles";
}
<div class="toolbar">
    <h1>Edit role</h1>
    <div class="toolbar-actions">
        @await Html.PartialAsync("Components/_Button", new UiButton("Back to roles", Href: "/roles", Variant: "outline"))
    </div>
</div>

<section class="card" style="max-width: 34rem;">
    <form action="/roles/@roleId" method="post">
        @Html.AntiForgeryToken()
        @await Html.PartialAsync("Components/_Field", new UiField(
            "Name", "Role name", "text", Model.Name, "for example Administrator",
            Required: true, Autocomplete: "off",
            IsInvalid: ViewData.ModelState["Name"]?.Errors.Count > 0,
            Error: ViewData.ModelState["Name"]?.Errors.FirstOrDefault()?.ErrorMessage))
        <div class="btn-row">
            @await Html.PartialAsync("Components/_Button", new UiButton("Save changes", Type: "submit"))
            @await Html.PartialAsync("Components/_Button", new UiButton("Cancel", Href: "/roles", Variant: "outline"))
        </div>
    </form>
</section>
