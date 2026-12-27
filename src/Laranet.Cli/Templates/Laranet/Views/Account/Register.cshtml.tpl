@model AccountController.RegisterForm
@{
    Layout = "_AuthLayout";
    ViewData["Title"] = "Create account";
}
<h1 style="margin-top: 1.25rem;">Create an account</h1>
<p class="subtitle">At least 12 characters, one uppercase letter, one digit, and one symbol.</p>

@await Html.PartialAsync("Components/_ValidationSummary")

<form asp-controller="Account" asp-action="Register" method="post" novalidate>
    @Html.AntiForgeryToken()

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

    @await Html.PartialAsync("Components/_Field", new UiField(
        "Password", "Password", "password", null, "Choose a password",
        Required: true, Autocomplete: "new-password",
        IsInvalid: ViewData.ModelState["Password"]?.Errors.Count > 0,
        Error: ViewData.ModelState["Password"]?.Errors.FirstOrDefault()?.ErrorMessage))

    @await Html.PartialAsync("Components/_Button", new UiButton("Create account", Type: "submit", Variant: "primary"))
</form>

<div class="auth-links">
    <a asp-controller="Account" asp-action="Login">Already have an account? Sign in</a>
</div>
