@inject Microsoft.Extensions.Configuration.IConfiguration Configuration
@inject Microsoft.AspNetCore.Hosting.IWebHostEnvironment HostEnvironment
@{
    Layout = "_Layout";
    ViewData["Title"] = "Welcome";
}
<div class="card">
    <header class="brand">
        <span class="logo">L</span>
        <div class="brand-text">
            <strong>Laranet</strong>
            <small>v{{LaranetVersion}}</small>
        </div>
    </header>

    <h1>Welcome to @(Configuration["Application:Name"] ?? "{{ProjectName}}")</h1>
    <p>Your application is up and running. Everything below comes from the generated configuration.</p>

    <dl class="status">
        <div>
            <dt>Application</dt>
            <dd>@(Configuration["Application:Name"] ?? "{{ProjectName}}")</dd>
        </div>
        <div>
            <dt>Version</dt>
            <dd>@(Configuration["Application:Version"] ?? "1.0.0")</dd>
        </div>
        <div>
            <dt>Environment</dt>
            <dd>@HostEnvironment.EnvironmentName</dd>
        </div>
        <div class="running">
            <dt>Status</dt>
            <dd>Running</dd>
        </div>
    </dl>

    <nav class="nav">
        <a href="/health">Health</a>
        <a href="/openapi/v1.json">OpenAPI</a>
        <a href="/scalar/v1">API reference</a>
        <a class="secondary" href="https://github.com/TheJavaZ/Laranet">Laranet docs</a>
    </nav>
</div>
