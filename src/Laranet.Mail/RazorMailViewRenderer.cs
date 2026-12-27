using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Razor;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Laranet.Mail;

/// <summary>
/// Native ASP.NET Core Razor renderer for mail views. Views are looked up under
/// <c>Views/Mail/&lt;Name&gt;.cshtml</c>; the generated project compiles them with the
/// Razor SDK. Razor services are resolved only when a view is rendered, so applications
/// that never render views start normally. Rendered views have no <c>HttpContext</c>
/// request scope; a fresh DI scope is created for each render.
/// </summary>
/// <param name="services">The service provider used to resolve Razor services and create the minimal HTTP context.</param>
public sealed class RazorMailViewRenderer(IServiceProvider services) : IMailViewRenderer
{
    /// <inheritdoc />
    public async Task<string> RenderAsync(
        string viewName,
        object? model = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(viewName);

        cancellationToken.ThrowIfCancellationRequested();

        using var scope = services.CreateScope();
        var scopedServices = scope.ServiceProvider;
        var viewEngine = scopedServices.GetService<IRazorViewEngine>();
        var tempDataProvider = scopedServices.GetService<ITempDataProvider>();

        if (viewEngine is null || tempDataProvider is null)
        {
            throw new InvalidOperationException(
                "Mail views require MVC/Razor view services. Call AddControllersWithViews() " +
                "or AddRazorPages() in Program.cs before sending a mailable with ViewName.");
        }

        var httpContext = new DefaultHttpContext { RequestServices = scopedServices };
        var actionContext = new ActionContext(
            httpContext,
            new RouteData(),
            new Microsoft.AspNetCore.Mvc.Abstractions.ActionDescriptor());
        var viewPath = $"/Views/Mail/{viewName}.cshtml";
        var viewResult = viewEngine.GetView(
            executingFilePath: null,
            viewPath,
            isMainPage: true);

        if (!viewResult.Success)
        {
            viewResult = viewEngine.FindView(actionContext, viewPath, isMainPage: true);
        }

        if (!viewResult.Success || viewResult.View is null)
        {
            throw new InvalidOperationException(
                $"Mail view '{viewPath}' was not found. Generate it with " +
                "'laranet make:mail <Name> --view' or add the view to Views/Mail/.");
        }

        var viewData = new ViewDataDictionary(
            new EmptyModelMetadataProvider(),
            new ModelStateDictionary())
        {
            Model = model,
        };
        var tempData = new TempDataDictionary(httpContext, tempDataProvider);
        await using var writer = new StringWriter();
        var viewContext = new ViewContext(
            actionContext,
            viewResult.View,
            viewData,
            tempData,
            writer,
            new HtmlHelperOptions());

        await viewResult.View.RenderAsync(viewContext);

        return writer.ToString();
    }
}
