@inject Microsoft.AspNetCore.Hosting.IWebHostEnvironment HostEnvironment
@inject Microsoft.Extensions.Configuration.IConfiguration Configuration
@{
    var isAuthenticated = User.Identity?.IsAuthenticated == true;
    var applicationName = Configuration["Application:Name"] ?? "{{ProjectName}}";
}
<header class="topbar">
    <button type="button" class="sidebar-toggle" data-sidebar-toggle
            aria-controls="sidebar" aria-expanded="false" aria-label="Toggle navigation">
        <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor"
             stroke-width="2" stroke-linecap="round" aria-hidden="true">
            <path d="M4 7h16M4 12h16M4 17h16" />
        </svg>
    </button>
    <span class="topbar-title">@applicationName</span>
    <div class="topbar-actions">
        @if (HostEnvironment.IsDevelopment())
        {
            <span class="env-badge">@HostEnvironment.EnvironmentName</span>
        }
        @if (isAuthenticated)
        {
            <details class="avatar-menu">
                <summary aria-label="Account menu">
                    @await Html.PartialAsync("Components/_Avatar", new UiAvatar(User.Identity?.Name ?? "?"))
                </summary>
                <div class="avatar-menu-panel">
                    <a href="/profile">Profile</a>
                    <form asp-controller="Account" asp-action="Logout" method="post">
                        @Html.AntiForgeryToken()
                        <button type="submit">Sign out</button>
                    </form>
                </div>
            </details>
        }
        else
        {
            <a class="btn btn-outline btn-sm" href="/login">Login</a>
        }
    </div>
</header>
