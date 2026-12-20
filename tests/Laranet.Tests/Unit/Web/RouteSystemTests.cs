using Laranet.Web;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Laranet.Tests.Unit.Web;

public class RouteSystemTests
{
    [Fact]
    public void Route_ShouldCollectMethodsPatternsAndNames()
    {
        using var scope = RouteScope.Begin();

        Route.Get("/products", Products);
        Route.Post("/products", Products);
        Route.Put("/api/products/{id}", Products);
        Route.Patch("/api/products/{id}", Products);
        Route.Delete("/api/products/{id}", Products);

        Route.Group("/api/admin", group =>
        {
            group.Get("/users", Products).Name("admin.users.index");

            group.Group("/audit", nested =>
            {
                nested.Get("/events", Products);
            });
        });

        Assert.Equal(7, scope.Routes.Count);
        Assert.Equal("GET", scope.Routes[0].Method);
        Assert.Equal("/products", scope.Routes[0].Pattern);
        Assert.Equal("POST", scope.Routes[1].Method);
        Assert.Equal("/api/products/{id}", scope.Routes[2].Pattern);
        Assert.Equal("/api/admin/users", scope.Routes[5].Pattern);
        Assert.Equal("admin.users.index", scope.Routes[5].EndpointName);
        Assert.Equal("/api/admin/audit/events", scope.Routes[6].Pattern);
    }

    [Fact]
    public void Route_ShouldRejectDeclarationsOutsideAScope()
    {
        var exception = Assert.Throws<InvalidOperationException>(
            () => Route.Get("/outside", Products));

        Assert.Contains("MapLaranetRoutes", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task MappedRoutes_ShouldRespondAsNativeEndpoints()
    {
        using var host = await new HostBuilder()
            .ConfigureWebHost(web => web
                .UseTestServer()
                .ConfigureServices(services => services.AddRouting())
                .Configure(app =>
                {
                    app.UseRouting();
                    app.UseEndpoints(endpoints => endpoints.MapLaranetRoutes(() =>
                    {
                        Route.Get("/hello", Products);
                        Route.Group("/api", group =>
                        {
                            group.Get("/ping", (Func<HttpContext, Task>)(context =>
                                context.Response.WriteAsync("pong")));
                        });
                    }));
                }))
            .StartAsync();

        var client = host.GetTestClient();

        Assert.Equal("ok", await client.GetStringAsync("/hello"));
        Assert.Equal("pong", await client.GetStringAsync("/api/ping"));
    }

    private static Task Products(HttpContext context) =>
        context.Response.WriteAsync("ok");
}
