using Laranet.Mail;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Razor;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewEngines;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.DependencyInjection;

namespace Laranet.Tests.Unit.Mail;

public class RazorMailViewRendererTests
{
    [Fact]
    public async Task RenderAsync_ShouldResolveMailViewAndPassModel()
    {
        var view = new CapturingView();
        var engine = new StubViewEngine(view);
        var services = new ServiceCollection()
            .AddSingleton<Microsoft.AspNetCore.Mvc.Razor.IRazorViewEngine>(engine)
            .AddSingleton<ITempDataProvider, StubTempDataProvider>()
            .BuildServiceProvider();
        var renderer = new RazorMailViewRenderer(services);
        var model = new { Name = "Javier" };

        var html = await renderer.RenderAsync("Welcome", model);

        Assert.Equal("/Views/Mail/Welcome.cshtml", engine.LastViewPath);
        Assert.Same(model, view.LastViewData?.Model);
        Assert.Equal("<p>Rendered</p>", html);
    }

    [Fact]
    public async Task RenderAsync_ShouldThrow_WhenViewIsMissing()
    {
        var engine = new StubViewEngine(null);
        var services = new ServiceCollection()
            .AddSingleton<Microsoft.AspNetCore.Mvc.Razor.IRazorViewEngine>(engine)
            .AddSingleton<ITempDataProvider, StubTempDataProvider>()
            .BuildServiceProvider();
        var renderer = new RazorMailViewRenderer(services);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => renderer.RenderAsync("Missing"));

        Assert.Contains("Views/Mail/Missing.cshtml", exception.Message, StringComparison.Ordinal);
        Assert.Contains("make:mail", exception.Message, StringComparison.Ordinal);
    }

    private sealed class StubViewEngine(IView? view) : IRazorViewEngine
    {
        public string? LastViewPath { get; private set; }

        public ViewEngineResult FindView(
            ActionContext actionContext, string viewName, bool isMainPage)
        {
            LastViewPath = viewName;

            return view is null
                ? ViewEngineResult.NotFound(viewName, [])
                : ViewEngineResult.Found(viewName, view);
        }

        public ViewEngineResult GetView(
            string? executingFilePath, string viewPath, bool isMainPage)
        {
            LastViewPath = viewPath;

            return view is null
                ? ViewEngineResult.NotFound(viewPath, [])
                : ViewEngineResult.Found(viewPath, view);
        }

        public RazorPageResult FindPage(ActionContext actionContext, string pageName) =>
            new(pageName, []);

        public RazorPageResult GetPage(string? executingFilePath, string pagePath) =>
            new(pagePath, []);

        public string? GetAbsolutePath(string? executingFilePath, string? pagePath) => pagePath;

        public IReadOnlyList<string> ViewLocationFormats => [];
        public IReadOnlyList<string> AreaViewLocationFormats => [];
        public IReadOnlyList<string> PageViewLocationFormats => ["/Views/Mail/{0}.cshtml"];
        public IReadOnlyList<string> AreaPageViewLocationFormats => [];
    }

    private sealed class CapturingView : IView
    {
        public string Path => "/Views/Mail/Welcome.cshtml";
        public ViewDataDictionary? LastViewData { get; private set; }

        public async Task RenderAsync(ViewContext context)
        {
            LastViewData = context.ViewData;
            await context.Writer.WriteAsync("<p>Rendered</p>");
        }
    }

    private sealed class StubTempDataProvider : ITempDataProvider
    {
        public IDictionary<string, object> LoadTempData(HttpContext context) =>
            new Dictionary<string, object>();

        public void SaveTempData(HttpContext context, IDictionary<string, object> values)
        {
        }
    }
}
