@{
    Layout = null;
    ViewData["Title"] = "Error";
    var statusCode = ViewData["StatusCode"] as int? ?? 500;
}
<!DOCTYPE html>
<html lang="en">
<head>
    <meta charset="utf-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1" />
    <title>@statusCode — @ViewData["Title"]</title>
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
            width: min(32rem, 100%);
            padding: 2.5rem;
            border: 1px solid #e2e8f0;
            border-radius: 1rem;
            background: #ffffff;
        }
        .code { font-size: 3rem; font-weight: 700; color: #0284c7; margin: 0; }
        h1 { font-size: 1.25rem; margin: 0.5rem 0 1rem; }
        a { color: #0284c7; }
    </style>
</head>
<body>
    <main class="card">
        <p class="code">@statusCode</p>
        <h1>@ViewData["Title"]</h1>
        <p>The request could not be completed. Check the address and try again.</p>
        <a href="/">Back to the welcome page</a>
    </main>
</body>
</html>
