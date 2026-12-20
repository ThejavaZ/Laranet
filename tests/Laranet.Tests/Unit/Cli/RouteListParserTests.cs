using Laranet.Cli.Commands;

namespace Laranet.Tests.Unit.Cli;

public class RouteListParserTests
{
    [Fact]
    public void Parse_ShouldReadFacadeGroupsAndNativeRoutes()
    {
        const string source = """
            using Laranet.Web;

            app.MapLaranetRoutes(() =>
            {
                Route.Get("/health", Health);
                Route.Group("/api/admin", group =>
                {
                    group.Get("/users", Users).Name("admin.users.index");
                    group.Group("/audit", nested =>
                    {
                        nested.Post("/events", Events);
                    });
                });
                Route.Delete("/products/{id}", Delete);
            });
            app.MapGet("/status", () => Results.Ok(new { }));
            app.MapControllerRoute(name: "web", pattern: "{controller=Home}/{action=Welcome}/{id?}");
            [HttpPost("api/orders")]
            public IActionResult Store() => Ok();
            """;

        var entries = RouteListParser.Parse(source, "Web.cs");

        Assert.Equal(7, entries.Count);

        Assert.Equal("ANY", entries[0].Method);
        Assert.Equal("{controller=Home}/{action=Welcome}/{id?}", entries[0].Path);

        Assert.Equal("GET", entries[1].Method);
        Assert.Equal("/health", entries[1].Path);

        Assert.Equal("GET", entries[2].Method);
        Assert.Equal("/api/admin/users", entries[2].Path);
        Assert.Equal("admin.users.index", entries[2].Name);

        Assert.Equal("POST", entries[3].Method);
        Assert.Equal("/api/admin/audit/events", entries[3].Path);

        Assert.Equal("DELETE", entries[4].Method);
        Assert.Equal("/products/{id}", entries[4].Path);
        Assert.Null(entries[4].Name);

        Assert.Equal("GET", entries[5].Method);
        Assert.Equal("/status", entries[5].Path);

        Assert.Equal("POST", entries[6].Method);
        Assert.Equal("/api/orders", entries[6].Path);
        Assert.All(entries, entry => Assert.Equal("Web.cs", entry.Source));
    }

    [Fact]
    public void Parse_ShouldReturnEmpty_WhenNoRoutesAreDeclared()
    {
        var entries = RouteListParser.Parse("namespace Demo;\npublic static class Web { }", "Web.cs");

        Assert.Empty(entries);
    }
}
