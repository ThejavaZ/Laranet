@model TenantsController.TenantForm
@{
    ViewData["Title"] = $"Edit {Model.Name}";
    ViewData["ActiveNav"] = "tenants";
}
<div class="toolbar">
    <h1>Edit tenant</h1>
    <div class="toolbar-actions">
        @await Html.PartialAsync("Components/_Button", new UiButton("Back to tenants", Href: "/tenants", Variant: "outline"))
    </div>
</div>

<section class="card" style="max-width: 34rem;">
    <form action="/tenants/@Model.Id" method="post">
        @Html.AntiForgeryToken()
        @await Html.PartialAsync("Components/_Field", new UiField(
            "Name", "Name", "text", Model.Name, "for example Acme Corp",
            Required: true, Autocomplete: "off",
            IsInvalid: ViewData.ModelState["Name"]?.Errors.Count > 0,
            Error: ViewData.ModelState["Name"]?.Errors.FirstOrDefault()?.ErrorMessage))
        @await Html.PartialAsync("Components/_Field", new UiField(
            "Slug", "Slug", "text", Model.Slug, "optional URL-safe slug",
            Autocomplete: "off"))
        <label class="form-label">
            <input type="checkbox" name="IsActive" value="true" checked="@Model.IsActive" />
            Active
        </label>
        <div class="btn-row">
            @await Html.PartialAsync("Components/_Button", new UiButton("Save changes", Type: "submit"))
            @await Html.PartialAsync("Components/_Button", new UiButton("Cancel", Href: "/tenants", Variant: "outline"))
        </div>
    </form>
</section>
