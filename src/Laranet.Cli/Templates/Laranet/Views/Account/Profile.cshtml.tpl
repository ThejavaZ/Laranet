@model AccountController.ProfileForm
@{
    ViewData["Title"] = "Profile";
    ViewData["ActiveNav"] = "profile";
}
<div class="card-header">
    <h1>Profile</h1>
    @await Html.PartialAsync("Components/_Badge", new UiBadge("Account", "neutral"))
</div>

@if (TempData["Status"] is string status)
{
    @await Html.PartialAsync("Components/_Alert", new UiAlert(status, "success"))
}

<section class="card">
    <div class="profile-header">
        @await Html.PartialAsync("Components/_Avatar", new UiAvatar(Model.Name, Size: "lg"))
        <div class="profile-meta">
            <h1>@(string.IsNullOrWhiteSpace(Model.Name) ? "Your profile" : Model.Name)</h1>
            <p>@Model.Email</p>
        </div>
    </div>

    <form asp-controller="Account" asp-action="Profile" method="post">
        @Html.AntiForgeryToken()
        @await Html.PartialAsync("Components/_Field", new UiField(
            "Name", "Display name", "text", Model.Name, "Your name",
            Required: true, Autocomplete: "name",
            IsInvalid: ViewData.ModelState["Name"]?.Errors.Count > 0,
            Error: ViewData.ModelState["Name"]?.Errors.FirstOrDefault()?.ErrorMessage))
        <div class="form-field">
            <label class="form-label" for="Email">Email</label>
            <input class="form-input" id="Email" value="@Model.Email" disabled />
            <p class="form-hint">Email changes should be verified before they are applied.</p>
        </div>
        @await Html.PartialAsync("Components/_Button", new UiButton("Save profile", Type: "submit"))
    </form>
</section>
