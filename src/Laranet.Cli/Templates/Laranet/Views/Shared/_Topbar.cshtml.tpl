@inject Microsoft.AspNetCore.Hosting.IWebHostEnvironment HostEnvironment
@if (HostEnvironment.IsDevelopment())
{
    <div class="topbar" role="note">
        <span>Built with Laranet — native .NET, expressive conventions.</span>
        <span class="env-badge">@HostEnvironment.EnvironmentName</span>
    </div>
}
