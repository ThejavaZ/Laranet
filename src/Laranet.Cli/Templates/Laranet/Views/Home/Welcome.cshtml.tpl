@model HomeController.DashboardModel
@inject Microsoft.Extensions.Configuration.IConfiguration Configuration
@inject Microsoft.AspNetCore.Hosting.IWebHostEnvironment HostEnvironment
@{
    ViewData["Title"] = "Dashboard";
    ViewData["ActiveNav"] = "home";
    var applicationName = Configuration["Application:Name"] ?? "{{ProjectName}}";
    ViewData["BrandSubtitle"] = "v{{LaranetVersion}}";
}
<section class="hero">
    @await Html.PartialAsync("_Brand", null, ViewData)
    <h1 style="margin-top: 1.25rem;">Welcome to @applicationName</h1>
    <p>Your application is running. Totals below come from the generated configuration and database.</p>
    <div class="btn-row" style="margin-top: 1.25rem;">
        @await Html.PartialAsync("Components/_Button", new UiButton("API reference", "/scalar/v1", "outline"))
        @await Html.PartialAsync("Components/_Button", new UiButton("Health", "/health", "outline"))
        @await Html.PartialAsync("Components/_Button", new UiButton("Laranet docs", "https://github.com/TheJavaZ/Laranet", "outline"))
    </div>
</section>

<div class="stat-grid">
    @await Html.PartialAsync("Components/_Stat", new UiStat(
        "Users",
        Model.Users?.ToString() ?? "—",
        Model.Users is null ? "Database not ready" : "Registered accounts"))
    @await Html.PartialAsync("Components/_Stat", new UiStat(
        "Roles",
        Model.Roles?.ToString() ?? "—",
        Model.Roles is null ? "Database not ready" : "Identity roles"))
    @await Html.PartialAsync("Components/_Stat", new UiStat(
        "Permissions",
        Model.Permissions?.ToString() ?? "—",
        Model.Permissions is null ? "Run laranet install:permission" : "Permission catalog"))
    @await Html.PartialAsync("Components/_Stat", new UiStat(
        "Environment",
        HostEnvironment.EnvironmentName,
        "Application status: running"))
</div>

@if (HostEnvironment.IsDevelopment())
{
    <div class="card">
        <div class="card-header">
            <h2>Get started</h2>
            @await Html.PartialAsync("Components/_Badge", new UiBadge("Ready", "success"))
        </div>
        <p>Sign in with the seeded administrator, browse users, or explore the generated API with Scalar.</p>
        <div class="btn-row">
            @await Html.PartialAsync("Components/_Button", new UiButton("Sign in", "/login", "primary"))
            @await Html.PartialAsync("Components/_Button", new UiButton("OpenAPI", "/openapi/v1.json", "outline"))
        </div>
    </div>
}
