@inject Microsoft.Extensions.Configuration.IConfiguration Configuration
@inject Microsoft.AspNetCore.Hosting.IWebHostEnvironment HostEnvironment
@{
    Layout = null;
    ViewData["Title"] = "Welcome";
}
<!DOCTYPE html>
<html lang="en" class="h-full">
<head>
    <meta charset="utf-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1" />
    <link rel="icon" href="/favicon.svg" type="image/svg+xml" />
    <link rel="stylesheet" href="/css/app.css" />
    <title>@ViewData["Title"] — @(Configuration["Application:Name"] ?? "{{ProjectName}}")</title>
</head>
<body class="grid min-h-full place-items-center bg-gradient-to-br from-slate-50 to-sky-100 p-6 font-sans text-slate-800 antialiased sm:p-10">
    <main class="w-full max-w-2xl rounded-2xl border border-slate-200 bg-white p-8 shadow-xl shadow-slate-900/5 sm:p-10">
        <header class="mb-8 flex items-center gap-3">
            <span class="grid h-10 w-10 place-items-center rounded-xl bg-sky-600 text-lg font-bold text-white">L</span>
            <div>
                <strong class="block leading-tight text-slate-900">Laranet</strong>
                <small class="text-sm text-slate-500">v{{LaranetVersion}}</small>
            </div>
        </header>

        <h1 class="mb-2 text-2xl font-semibold tracking-tight text-slate-900 sm:text-3xl">
            Welcome to @(Configuration["Application:Name"] ?? "{{ProjectName}}")
        </h1>
        <p class="text-base leading-relaxed text-slate-600">
            Your application is up and running. Everything below comes from the generated configuration.
        </p>

        <dl class="my-6 grid grid-cols-2 gap-3 sm:grid-cols-4">
            <div class="rounded-lg bg-slate-100 px-4 py-3">
                <dt class="text-xs font-medium uppercase tracking-wide text-slate-500">Application</dt>
                <dd class="mt-1 truncate text-sm font-semibold text-slate-900">@(Configuration["Application:Name"] ?? "{{ProjectName}}")</dd>
            </div>
            <div class="rounded-lg bg-slate-100 px-4 py-3">
                <dt class="text-xs font-medium uppercase tracking-wide text-slate-500">Version</dt>
                <dd class="mt-1 text-sm font-semibold text-slate-900">@(Configuration["Application:Version"] ?? "1.0.0")</dd>
            </div>
            <div class="rounded-lg bg-slate-100 px-4 py-3">
                <dt class="text-xs font-medium uppercase tracking-wide text-slate-500">Environment</dt>
                <dd class="mt-1 text-sm font-semibold text-slate-900">@HostEnvironment.EnvironmentName</dd>
            </div>
            <div class="rounded-lg bg-emerald-50 px-4 py-3">
                <dt class="text-xs font-medium uppercase tracking-wide text-emerald-700">Status</dt>
                <dd class="mt-1 text-sm font-semibold text-emerald-900">Running</dd>
            </div>
        </dl>

        <nav class="flex flex-wrap gap-2">
            <a href="/health" class="rounded-lg bg-sky-600 px-4 py-2 text-sm font-medium text-white transition hover:bg-sky-700">Health</a>
            <a href="/openapi/v1.json" class="rounded-lg bg-sky-600 px-4 py-2 text-sm font-medium text-white transition hover:bg-sky-700">OpenAPI</a>
            <a href="/scalar/v1" class="rounded-lg bg-sky-600 px-4 py-2 text-sm font-medium text-white transition hover:bg-sky-700">API reference</a>
            <a href="https://github.com/TheJavaZ/Laranet" class="rounded-lg bg-slate-200 px-4 py-2 text-sm font-medium text-slate-700 transition hover:bg-slate-300">Laranet docs</a>
        </nav>
    </main>
</body>
</html>
