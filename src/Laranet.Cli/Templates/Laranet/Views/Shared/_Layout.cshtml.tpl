@inject Microsoft.Extensions.Configuration.IConfiguration Configuration
@{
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
<body>
    <div class="site-shell">
        @await Html.PartialAsync("_Topbar")
        @await Html.PartialAsync("_Navbar")
        <main class="site-main">
            @RenderBody()
        </main>
        @await Html.PartialAsync("_Footer")
    </div>
    @await RenderSectionAsync("Scripts", required: false)
</body>
</html>
