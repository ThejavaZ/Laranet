@model PermissionsController.PermissionForm
@{
    var id = (int)ViewData["Id"]!;
    ViewData["Title"] = $"Edit {Model.Name}";
    ViewData["ActiveNav"] = "permissions";
}
<div class="card-header">
    <h1>Edit permission</h1>
    @await Html.PartialAsync("Components/_Badge", new UiBadge("Editable", "success"))
</div>

<p><a href="/permissions">← Back to permissions</a></p>

<section class="card">
    <form action="/permissions/@id" method="post">
        @Html.AntiForgeryToken()
        @await Html.PartialAsync("Components/_Field", new UiField(
            "Name", "Permission name", "text", Model.Name, "students.view",
            Required: true, Autocomplete: "off",
            IsInvalid: ViewData.ModelState["Name"]?.Errors.Count > 0,
            Error: ViewData.ModelState["Name"]?.Errors.FirstOrDefault()?.ErrorMessage))
        @await Html.PartialAsync("Components/_Field", new UiField(
            "Description", "Description", "text", Model.Description, "Optional",
            Autocomplete: "off",
            IsInvalid: ViewData.ModelState["Description"]?.Errors.Count > 0,
            Error: ViewData.ModelState["Description"]?.Errors.FirstOrDefault()?.ErrorMessage))
        <div class="btn-row">
            @await Html.PartialAsync("Components/_Button", new UiButton("Save", Type: "submit"))
            @await Html.PartialAsync("Components/_Button", new UiButton("Cancel", Href: "/permissions", Variant: "outline"))
        </div>
    </form>
</section>
