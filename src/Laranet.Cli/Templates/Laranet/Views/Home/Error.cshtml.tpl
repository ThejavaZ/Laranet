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
    <link rel="icon" href="/favicon.svg" type="image/svg+xml" />
    <link rel="stylesheet" href="/css/app.css" />
    <title>@statusCode — @ViewData["Title"]</title>
</head>
<body class="auth-shell">
    <main class="auth-card">
        @await Html.PartialAsync("_Brand")
        <p class="subtitle" style="margin-top: 1.25rem;">Something went wrong</p>
        <h1>@statusCode — @ViewData["Title"]</h1>
        <p>The request could not be completed. Check the address and try again.</p>
        @await Html.PartialAsync("Components/_Button", new UiButton("Back to home", "/", "secondary"))
    </main>
</body>
</html>
