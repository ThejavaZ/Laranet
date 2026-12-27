@inject Microsoft.AspNetCore.Hosting.IWebHostEnvironment HostEnvironment
@inject Microsoft.Extensions.Configuration.IConfiguration Configuration
@{
    ViewData["BrandSubtitle"] = HostEnvironment.EnvironmentName;
    var applicationName = Configuration["Application:Name"] ?? "{{ProjectName}}";
}
<!DOCTYPE html>
<html lang="en">
<head>
    <meta charset="utf-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1" />
    <link rel="icon" href="/favicon.svg" type="image/svg+xml" />
    <link rel="stylesheet" href="/css/app.css" />
    <script src="/js/app.js" defer></script>
    <title>@ViewData["Title"] — @applicationName</title>
</head>
<body class="auth-shell">
    <main class="auth-card">
        @await Html.PartialAsync("_Brand", null, ViewData)
        @RenderBody()
    </main>
    @await RenderSectionAsync("Scripts", required: false)
</body>
</html>
