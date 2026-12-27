@inject Microsoft.Extensions.Configuration.IConfiguration Configuration
@{
    var isAuthenticated = User.Identity?.IsAuthenticated == true;
    var active = ViewData["ActiveNav"] as string;
}
<nav class="site-navbar" aria-label="Main navigation">
    <a class="site-brand" href="/">
        @await Html.PartialAsync("_Brand", null, ViewData)
    </a>
    <div class="site-nav-links">
        <a href="/" aria-current="@(active == "home" ? "page" : null)">Home</a>
        @if (isAuthenticated)
        {
            <a href="/users" aria-current="@(active == "users" ? "page" : null)">Users</a>
            <a href="/profile" aria-current="@(active == "profile" ? "page" : null)">Profile</a>
            <form asp-controller="Account" asp-action="Logout" method="post">
                @Html.AntiForgeryToken()
                <button type="submit" class="btn btn-link btn-sm">Sign out</button>
            </form>
        }
        else
        {
            <a href="/login" aria-current="@(active == "login" ? "page" : null)">Login</a>
            @if (Configuration.GetValue("Auth:RegistrationEnabled", false))
            {
                <a href="/register" aria-current="@(active == "register" ? "page" : null)">Register</a>
            }
        }
    </div>
</nav>
