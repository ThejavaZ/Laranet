@model AccountController.LoginForm
@{
    Layout = "_AuthLayout";
    ViewData["Title"] = "Sign in";
}
<h1 style="margin-top: 1.25rem;">Sign in</h1>
<p class="subtitle">Use your Laranet account to continue.</p>

@await Html.PartialAsync("Components/_ValidationSummary")

<form asp-controller="Account" asp-action="Login" method="post" novalidate>
    @Html.AntiForgeryToken()
    <input type="hidden" name="ReturnUrl" value="@Model.ReturnUrl" />
    <input type="hidden" name="RememberMe" value="false" />

    @await Html.PartialAsync("Components/_Field", new UiField(
        "Email", "Email", "email", Model.Email, "you@example.com",
        Required: true, Autocomplete: "username",
        IsInvalid: ViewData.ModelState["Email"]?.Errors.Count > 0,
        Error: ViewData.ModelState["Email"]?.Errors.FirstOrDefault()?.ErrorMessage))

    @await Html.PartialAsync("Components/_Field", new UiField(
        "Password", "Password", "password", null, "Your password",
        Required: true, Autocomplete: "current-password",
        IsInvalid: ViewData.ModelState["Password"]?.Errors.Count > 0,
        Error: ViewData.ModelState["Password"]?.Errors.FirstOrDefault()?.ErrorMessage))

    <div class="checkbox-row" style="margin-bottom: 1rem;">
        <input type="checkbox" id="RememberMe" name="RememberMe" value="true"
               @(Model.RememberMe ? "checked" : null) />
        <label for="RememberMe">Remember me</label>
    </div>

    @await Html.PartialAsync("Components/_Button", new UiButton("Sign in", Type: "submit", Variant: "primary"))
</form>

<div class="auth-links">
    <a asp-controller="Account" asp-action="ForgotPassword">Forgot password?</a>
    <a asp-controller="Account" asp-action="Register">Create an account</a>
</div>
