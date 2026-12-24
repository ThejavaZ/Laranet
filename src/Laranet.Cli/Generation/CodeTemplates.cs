namespace Laranet.Cli.Generation;

/// <summary>
/// Contains the source templates used by the generators.
/// </summary>
internal static class CodeTemplates
{
    private const string ModelTemplate = """
        namespace {{Namespace}};

        public class {{Name}}
        {
            public int Id { get; set; }
        }

        """;

    private const string ServiceTemplate = """
        namespace {{Namespace}};

        public sealed class {{Name}}
        {
        }

        """;

    private const string ServiceInterfaceTemplate = """
        namespace {{Namespace}};

        public interface I{{Name}}
        {
        }

        """;

    private const string ServiceWithInterfaceTemplate = """
        using {{InterfaceNamespace}};

        namespace {{Namespace}};

        public sealed class {{Name}} : I{{Name}}
        {
        }

        """;

    private const string ControllerTemplate = """
        using Microsoft.AspNetCore.Mvc;

        namespace {{Namespace}};

        [ApiController]
        [Route("api/[controller]")]
        public sealed class {{Name}} : ControllerBase
        {
            /// <summary>Lists resources.</summary>
            [HttpGet]
            public IActionResult Index() => Ok();

            /// <summary>Returns one resource by id.</summary>
            [HttpGet("{id}")]
            public IActionResult Show(string id) => Ok();

            /// <summary>Creates a resource.</summary>
            [HttpPost]
            public IActionResult Store() => Created();

            /// <summary>Updates a resource.</summary>
            [HttpPut("{id}")]
            public IActionResult Update(string id) => NoContent();

            /// <summary>Deletes a resource.</summary>
            [HttpDelete("{id}")]
            public IActionResult Destroy(string id) => NoContent();
        }

        """;

    private const string MvcControllerTemplate = """
        using Microsoft.AspNetCore.Mvc;

        namespace {{Namespace}};

        public sealed class {{Name}} : Controller
        {
            /// <summary>Lists resources.</summary>
            public IActionResult Index() => View();

            /// <summary>Displays one resource.</summary>
            public IActionResult Show(string id) => View();

            /// <summary>Displays the creation form.</summary>
            public IActionResult Create() => View();

            /// <summary>Persists a new resource.</summary>
            [HttpPost]
            public IActionResult Store() => RedirectToAction(nameof(Index));

            /// <summary>Displays the edit form.</summary>
            public IActionResult Edit(string id) => View();

            /// <summary>Persists changes to a resource.</summary>
            [HttpPost]
            public IActionResult Update(string id) => RedirectToAction(nameof(Index));

            /// <summary>Deletes a resource.</summary>
            [HttpPost]
            public IActionResult Destroy(string id) => RedirectToAction(nameof(Index));
        }

        """;

    private const string MiddlewareTemplate = """
        using Microsoft.AspNetCore.Http;

        namespace {{Namespace}};

        public sealed class {{Name}}
        {
            private readonly RequestDelegate _next;

            public {{Name}}(RequestDelegate next)
            {
                _next = next;
            }

            public async Task InvokeAsync(HttpContext context)
            {
                await _next(context);
            }
        }

        """;

    private const string RepositoryTemplate = """
        namespace {{Namespace}};

        /// <summary>
        /// Optional repository scaffold. Use it only when the abstraction is justified.
        /// </summary>
        public sealed class {{Name}}
        {
        }

        """;

    private const string RepositoryInterfaceTemplate = """
        namespace {{Namespace}};

        /// <summary>
        /// Optional repository contract. Use it only when the abstraction is justified.
        /// </summary>
        public interface I{{Name}}
        {
        }

        """;

    private const string RepositoryWithInterfaceTemplate = """
        namespace {{Namespace}};

        /// <summary>
        /// Optional repository scaffold. Use it only when the abstraction is justified.
        /// </summary>
        public sealed class {{Name}} : I{{Name}}
        {
        }

        """;

    public static string Model(string @namespace, string name)
    {
        return TemplateRenderer.Render(ModelTemplate, @namespace, name);
    }

    public static string Service(string @namespace, string name)
    {
        return TemplateRenderer.Render(ServiceTemplate, @namespace, name);
    }

    public static string ServiceInterface(string @namespace, string name)
    {
        return TemplateRenderer.Render(ServiceInterfaceTemplate, @namespace, name);
    }

    public static string ServiceWithInterface(
        string @namespace,
        string name,
        string interfaceNamespace)
    {
        return TemplateRenderer.Render(
            ServiceWithInterfaceTemplate,
            new Dictionary<string, string>
            {
                ["Namespace"] = @namespace,
                ["Name"] = name,
                ["InterfaceNamespace"] = interfaceNamespace,
            });
    }

    public static string Controller(string @namespace, string name)
    {
        return TemplateRenderer.Render(ControllerTemplate, @namespace, name);
    }

    public static string MvcController(string @namespace, string name)
    {
        return TemplateRenderer.Render(MvcControllerTemplate, @namespace, name);
    }

    public static string Middleware(string @namespace, string name)
    {
        return TemplateRenderer.Render(MiddlewareTemplate, @namespace, name);
    }

    public static string Repository(string @namespace, string name)
    {
        return TemplateRenderer.Render(RepositoryTemplate, @namespace, name);
    }

    public static string RepositoryInterface(string @namespace, string name)
    {
        return TemplateRenderer.Render(RepositoryInterfaceTemplate, @namespace, name);
    }

    public static string RepositoryWithInterface(string @namespace, string name)
    {
        return TemplateRenderer.Render(RepositoryWithInterfaceTemplate, @namespace, name);
    }

}
