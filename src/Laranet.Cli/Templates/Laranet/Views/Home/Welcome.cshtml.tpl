@inject Microsoft.Extensions.Configuration.IConfiguration Configuration
@inject Microsoft.AspNetCore.Hosting.IWebHostEnvironment HostEnvironment
@{
    Layout = null;
    ViewData["Title"] = "Welcome";
}
<!DOCTYPE html>
<html lang="en">
<head>
    <meta charset="utf-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1" />
    <title>@ViewData["Title"] — @(Configuration["Application:Name"] ?? "{{ProjectName}}")</title>
    <style>
        :root { color-scheme: light; }
        * { box-sizing: border-box; }
        body {
            margin: 0;
            min-height: 100vh;
            display: grid;
            place-items: center;
            padding: 2rem;
            font-family: ui-sans-serif, system-ui, -apple-system, "Segoe UI", sans-serif;
            color: #1f2937;
            background: linear-gradient(135deg, #f8fafc 0%, #e0f2fe 100%);
        }
        .card {
            width: min(42rem, 100%);
            padding: 2.5rem;
            border: 1px solid #e2e8f0;
            border-radius: 1rem;
            background: #ffffff;
            box-shadow: 0 12px 32px rgba(15, 23, 42, 0.08);
        }
        .brand { display: flex; align-items: center; gap: 0.75rem; margin-bottom: 2rem; }
        .logo {
            display: grid;
            place-items: center;
            width: 2.5rem;
            height: 2.5rem;
            border-radius: 0.75rem;
            background: #0284c7;
            color: #ffffff;
            font-weight: 700;
            font-size: 1.25rem;
        }
        .brand strong { display: block; line-height: 1.1; }
        .brand small { color: #64748b; }
        h1 { margin: 0 0 0.5rem; font-size: 1.75rem; }
        p { color: #475569; line-height: 1.6; }
        dl.status {
            display: grid;
            grid-template-columns: repeat(auto-fit, minmax(9rem, 1fr));
            gap: 1rem;
            margin: 1.5rem 0;
        }
        .status div {
            padding: 0.75rem 1rem;
            border-radius: 0.5rem;
            background: #f1f5f9;
        }
        .status dt { font-size: 0.75rem; text-transform: uppercase; color: #64748b; }
        .status dd { margin: 0.25rem 0 0; font-weight: 600; }
        nav { display: flex; flex-wrap: wrap; gap: 0.5rem; }
        nav a {
            padding: 0.5rem 0.9rem;
            border-radius: 0.5rem;
            background: #0284c7;
            color: #ffffff;
            text-decoration: none;
            font-size: 0.875rem;
        }
        nav a.secondary { background: #e2e8f0; color: #334155; }
        nav a:hover { filter: brightness(0.95); }
    </style>
</head>
<body>
    <main class="card">
        <header class="brand">
            <span class="logo">L</span>
            <div>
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
            <div>
                <dt>Status</dt>
                <dd>Running</dd>
            </div>
        </dl>

        <nav>
            <a href="/health">Health</a>
            <a href="/openapi/v1.json">OpenAPI</a>
            <a href="/scalar/v1">API reference</a>
            <a class="secondary" href="https://github.com/TheJavaZ/Laranet">Laranet docs</a>
        </nav>
    </main>
</body>
</html>
