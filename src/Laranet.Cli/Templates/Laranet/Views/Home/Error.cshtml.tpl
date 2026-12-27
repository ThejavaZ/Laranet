@{
    Layout = null;
    var statusCode = ViewData["StatusCode"] as int? ?? 500;
    var title = ViewData["Title"] as string ?? "Error";
    var detail = ViewData["Detail"] as string;
    var stackTrace = ViewData["StackTrace"] as string;
}
<!DOCTYPE html>
<html lang="en">
<head>
    <meta charset="utf-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1" />
    <link rel="icon" href="/favicon.svg" type="image/svg+xml" />
    <link rel="stylesheet" href="/css/app.css" />
    <title>@statusCode — @title</title>
</head>
<body class="auth-shell">
    <main class="auth-card">
        @await Html.PartialAsync("_Brand")
        <p class="subtitle" style="margin-top: 1.25rem;">Something went wrong</p>
        <h1>@statusCode — @title</h1>
        <p>The request could not be completed. Check the address and try again.</p>
        @if (!string.IsNullOrEmpty(detail))
        {
            <details style="margin-bottom: 1rem;">
                <summary style="cursor: pointer; color: var(--muted);">Error details (Development)</summary>
                <pre style="white-space: pre-wrap; overflow-x: auto; font-size: 0.78rem; color: var(--danger-ink);">@detail</pre>
                @if (!string.IsNullOrEmpty(stackTrace))
                {
                    <pre style="white-space: pre-wrap; overflow-x: auto; font-size: 0.72rem; color: var(--muted);">@stackTrace</pre>
                }
            </details>
        }
        @await Html.PartialAsync("Components/_Button", new UiButton("Back to home", "/", "secondary"))
    </main>
</body>
</html>
