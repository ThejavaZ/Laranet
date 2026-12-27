@model UsersController.EditUserForm
@{
    var id = (string)ViewData["UserId"]!;
    ViewData["Title"] = $"Edit {Model.Email}";
    ViewData["ActiveNav"] = "users";
}
<div class="toolbar">
    <h1>Edit user</h1>
    <div class="toolbar-actions">
        @await Html.PartialAsync("Components/_Button", new UiButton("Back to users", Href: "/users", Variant: "outline"))
    </div>
</div>

<section class="card" style="max-width: 34rem;">
    <form action="/users/@id" method="post" novalidate>
        @Html.AntiForgeryToken()
        @await Html.PartialAsync("Components/_ValidationSummary")
        @await Html.PartialAsync("Components/_Field", new UiField(
            "Name", "Name", "text", Model.Name, "Your name",
            Required: true, Autocomplete: "name",
            IsInvalid: ViewData.ModelState["Name"]?.Errors.Count > 0,
            Error: ViewData.ModelState["Name"]?.Errors.FirstOrDefault()?.ErrorMessage))
        @await Html.PartialAsync("Components/_Field", new UiField(
            "Email", "Email", "email", Model.Email, "you@example.com",
            Required: true, Autocomplete: "email",
            IsInvalid: ViewData.ModelState["Email"]?.Errors.Count > 0,
            Error: ViewData.ModelState["Email"]?.Errors.FirstOrDefault()?.ErrorMessage))
        <div class="checkbox-row" style="margin-bottom: 1rem;">
            <input type="checkbox" id="Status" name="Status" value="true"
                   @(Model.Status ? "checked" : null) />
            <label for="Status">Active account</label>
        </div>
        <div class="btn-row">
            @await Html.PartialAsync("Components/_Button", new UiButton("Save changes", Type: "submit"))
            @await Html.PartialAsync("Components/_Button", new UiButton("Cancel", Href: "/users", Variant: "outline"))
        </div>
    </form>
</section>
