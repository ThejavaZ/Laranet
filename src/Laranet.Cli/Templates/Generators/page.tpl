@page
@{
    ViewData["Title"] = "{{PageName}}";
    Layout = null;
}
<!DOCTYPE html>
<html lang="en">
<head>
    <meta charset="utf-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1" />
    <title>@ViewData["Title"] — {{ProjectName}}</title>
    <style>
        :root { color-scheme: light; }
        body {
            margin: 0;
            min-height: 100vh;
            display: grid;
            place-items: center;
            padding: 2rem;
            font-family: ui-sans-serif, system-ui, -apple-system, "Segoe UI", sans-serif;
            color: #1f2937;
            background: #f8fafc;
        }
        .card {
            width: min(36rem, 100%);
            padding: 2rem;
            border: 1px solid #e2e8f0;
            border-radius: 1rem;
            background: #ffffff;
        }
        h1 { margin-top: 0; }
        code { background: #f1f5f9; padding: 0.1rem 0.3rem; border-radius: 0.25rem; }
    </style>
</head>
<body>
    <main class="card">
        <h1>{{PageName}}</h1>
        <p>STUB — replace this page with your content.</p>
        <p>Route: <code>{{Route}}</code></p>
    </main>
</body>
</html>
