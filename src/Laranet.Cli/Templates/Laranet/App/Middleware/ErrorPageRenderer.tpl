using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Razor;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewEngines;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Routing;

namespace {{RootNamespace}}.App.Middleware;

/// <summary>
/// Renders <c>Views/Home/Error.cshtml</c> for browser requests so navigation errors
/// show the branded page instead of an RFC 7807 JSON body.
/// </summary>
/// <remarks>
/// Razor services are resolved from the request scope only when a view is requested;
/// when MVC or the view is unavailable the caller falls back to the JSON payload.
/// </remarks>
internal static class ErrorPageRenderer
{
    /// <summary>
    /// Renders the error view into the response.
    /// </summary>
    /// <param name="context">The current request.</param>
    /// <param name="statusCode">The status code shown by the view.</param>
    /// <param name="title">The human-readable error title.</param>
    /// <param name="detail">Optional detail; development only.</param>
    /// <param name="stackTrace">Optional stack trace; development only.</param>
    /// <returns><see langword="true"/> when the view was rendered.</returns>
    public static async Task<bool> TryRenderAsync(
        HttpContext context,
        int statusCode,
        string title,
        string? detail,
        string? stackTrace)
    {
        var viewEngine = context.RequestServices.GetService<IRazorViewEngine>();
        var tempDataProvider = context.RequestServices.GetService<ITempDataProvider>();

        if (viewEngine is null || tempDataProvider is null)
        {
            return false;
        }

        using var scope = context.RequestServices.CreateScope();
        var scopedServices = scope.ServiceProvider;
        var httpContext = new DefaultHttpContext { RequestServices = scopedServices };
        var actionContext = new ActionContext(
            httpContext,
            new RouteData(),
            new Microsoft.AspNetCore.Mvc.Abstractions.ActionDescriptor());
        const string viewPath = "/Views/Home/Error.cshtml";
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
            return false;
        }

        var viewData = new ViewDataDictionary(
            new EmptyModelMetadataProvider(),
            new ModelStateDictionary())
        {
            ["StatusCode"] = statusCode,
            ["Title"] = title,
            ["Detail"] = detail,
            ["StackTrace"] = stackTrace,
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

        context.Response.ContentType = "text/html; charset=utf-8";
        await context.Response.WriteAsync(writer.ToString());

        return true;
    }
}
