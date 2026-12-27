@inject Microsoft.Extensions.Configuration.IConfiguration Configuration
@{
    var isAuthenticated = User.Identity?.IsAuthenticated == true;
    var active = ViewData["ActiveNav"] as string;
    var applicationName = Configuration["Application:Name"] ?? "{{ProjectName}}";
    var registrationEnabled = Configuration.GetValue("Auth:RegistrationEnabled", false);
}
<nav id="sidebar" class="sidebar" aria-label="Main navigation">
    <a class="sidebar-brand" href="/">
        <img src="/img/laranet-app-icon.png" alt="" width="30" height="30" />
        <span>@applicationName</span>
    </a>
    <div class="sidebar-scroll">
        <p class="sidebar-label">General</p>
        <a class="sidebar-link" href="/" aria-current="@(active == "home" ? "page" : null)">Dashboard</a>

        @if (isAuthenticated)
        {
            <p class="sidebar-label">Administration</p>
            <a class="sidebar-link" href="/users" aria-current="@(active == "users" ? "page" : null)">Users</a>
            <a class="sidebar-link" href="/roles" aria-current="@(active == "roles" ? "page" : null)">Roles</a>
            <a class="sidebar-link" href="/permissions" aria-current="@(active == "permissions" ? "page" : null)">Permissions</a>

            <p class="sidebar-label">Security</p>
            <a class="sidebar-link" href="/security/logins" aria-current="@(active == "logins" ? "page" : null)">External logins</a>
            <a class="sidebar-link" href="/security/tokens" aria-current="@(active == "tokens" ? "page" : null)">Tokens</a>
            <a class="sidebar-link" href="/profile" aria-current="@(active == "profile" ? "page" : null)">Profile</a>
        }
        else
        {
            <p class="sidebar-label">Account</p>
            <a class="sidebar-link" href="/login" aria-current="@(active == "login" ? "page" : null)">Login</a>
            @if (registrationEnabled)
            {
                <a class="sidebar-link" href="/register" aria-current="@(active == "register" ? "page" : null)">Register</a>
            }
        }
    </div>
</nav>
