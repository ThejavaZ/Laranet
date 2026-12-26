using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Options;

namespace Laranet.AspNetCore.Responses;

/// <summary>
/// Opt-in MVC action filter that converts native `ValidationProblemDetails` 400 results
/// into standardized validation envelopes. Registered by
/// <c>AddLaranetResponses</c> and inactive unless
/// <see cref="LaranetResponseOptions.MapValidationErrors"/> is enabled.
/// </summary>
/// <param name="options">The configured standardized response options.</param>
public sealed class LaranetValidationResponseFilter(
    IOptions<LaranetResponseOptions> options) : IActionFilter
{
    /// <inheritdoc />
    public void OnActionExecuting(ActionExecutingContext context)
    {
    }

    /// <inheritdoc />
    public void OnActionExecuted(ActionExecutedContext context)
    {
        var settings = options.Value;

        if (!settings.MapValidationErrors ||
            context.Result is not BadRequestObjectResult badRequest ||
            badRequest.Value is not ValidationProblemDetails problem)
        {
            return;
        }

        context.Result = LaranetResponse.Validation(
            problem.Errors,
            message: "Validation failed.",
            statusCode: settings.ValidationStatusCode);
    }
}
