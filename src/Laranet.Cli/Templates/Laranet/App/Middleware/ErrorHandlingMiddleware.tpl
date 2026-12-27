using System.Text.Json;

namespace {{RootNamespace}}.App.Middleware;

/// <summary>
/// Converts unhandled exceptions into the branded HTML error page for browsers and an
/// RFC 7807 problem response for API clients.
/// </summary>
/// <remarks>
/// Registered first in the pipeline so it also covers failures raised by later
/// middleware. In Development both representations include the message and the stack
/// trace; elsewhere neither leaks internals to the client.
/// </remarks>
public sealed class ErrorHandlingMiddleware(
    RequestDelegate next,
    IHostEnvironment environment,
    ILogger<ErrorHandlingMiddleware> logger)
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception exception)
        {
            await HandleAsync(context, exception);
        }
    }

    private async Task HandleAsync(HttpContext context, Exception exception)
    {
        if (context.Response.HasStarted)
        {
            logger.LogError(exception, "Unhandled exception after the response started");
            throw exception;
        }

        var isServerError = exception is not ArgumentException
            and not InvalidOperationException
            and not KeyNotFoundException;

        var status = isServerError
            ? StatusCodes.Status500InternalServerError
            : StatusCodes.Status400BadRequest;
        var title = isServerError
            ? "An unexpected error occurred"
            : "The request is invalid.";

        logger.LogError(exception, "Unhandled exception while handling {Method} {Path}",
            context.Request.Method, context.Request.Path);

        context.Response.Clear();
        context.Response.StatusCode = status;

        var accept = context.Request.Headers.Accept.ToString();
        var detail = environment.IsDevelopment() ? exception.Message : null;
        var stackTrace = environment.IsDevelopment() ? exception.StackTrace : null;

        // Browser navigations get the branded page; API clients keep the JSON contract.
        if (accept.Contains("text/html", StringComparison.OrdinalIgnoreCase) &&
            await ErrorPageRenderer.TryRenderAsync(
                context, status, title, detail, stackTrace))
        {
            return;
        }

        context.Response.ContentType = "application/problem+json";

        var payload = new Dictionary<string, object?>
        {
            ["type"] = $"https://tools.ietf.org/html/rfc9110#section-{status}",
            ["title"] = title,
            ["status"] = status,
            ["traceId"] = context.TraceIdentifier,
            ["code"] = isServerError ? "server.error" : "request.invalid",
        };

        if (detail is not null)
        {
            payload["detail"] = detail;
            payload["stackTrace"] = stackTrace;
        }

        await context.Response.WriteAsync(
            JsonSerializer.Serialize(payload, SerializerOptions));
    }
}
