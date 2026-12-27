@model AccountController.ForgotPasswordForm
@{
    Layout = "_AuthLayout";
    ViewData["Title"] = "Forgot password";
}
<h1 style="margin-top: 1.25rem;">Forgot your password?</h1>
<p class="subtitle">Enter your email and we will send a reset link if an account exists.</p>

@await Html.PartialAsync("Components/_ValidationSummary")

<form asp-controller="Account" asp-action="ForgotPassword" method="post" novalidate>
    @Html.AntiForgeryToken()

    @await Html.PartialAsync("Components/_Field", new UiField(
        "Email", "Email", "email", Model.Email, "you@example.com",
        Required: true, Autocomplete: "email",
        IsInvalid: ViewData.ModelState["Email"]?.Errors.Count > 0,
        Error: ViewData.ModelState["Email"]?.Errors.FirstOrDefault()?.ErrorMessage))

    @await Html.PartialAsync("Components/_Button", new UiButton("Send reset link", Type: "submit", Variant: "primary"))
</form>

<div class="auth-links">
    <a asp-controller="Account" asp-action="Login">Back to sign in</a>
</div>
