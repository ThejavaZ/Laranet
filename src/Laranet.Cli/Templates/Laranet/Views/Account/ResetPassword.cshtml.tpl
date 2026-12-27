@model AccountController.ResetPasswordForm
@{
    Layout = "_AuthLayout";
    ViewData["Title"] = "Reset password";
}
<h1 style="margin-top: 1.25rem;">Reset your password</h1>
<p class="subtitle">Choose a new password for your account.</p>

@await Html.PartialAsync("Components/_ValidationSummary")

<form asp-controller="Account" asp-action="ResetPassword" method="post" novalidate>
    @Html.AntiForgeryToken()
    <input type="hidden" name="Email" value="@Model.Email" />
    <input type="hidden" name="Token" value="@Model.Token" />

    @await Html.PartialAsync("Components/_Field", new UiField(
        "Password", "New password", "password", null, "Choose a new password",
        Required: true, Autocomplete: "new-password",
        IsInvalid: ViewData.ModelState["Password"]?.Errors.Count > 0,
        Error: ViewData.ModelState["Password"]?.Errors.FirstOrDefault()?.ErrorMessage))

    @await Html.PartialAsync("Components/_Button", new UiButton("Reset password", Type: "submit", Variant: "primary"))
</form>

<div class="auth-links">
    <a asp-controller="Account" asp-action="Login">Back to sign in</a>
</div>
