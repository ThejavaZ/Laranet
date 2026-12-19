using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Laranet.AspNetCore.Validation;

/// <summary>
/// Validates every action argument that has a registered FluentValidation validator and
/// short-circuits with a 400 when any of them fails.
/// </summary>
/// <remarks>
/// This is the controller counterpart of <see cref="FluentValidationEndpointFilter{TRequest}"/>,
/// which covers Minimal API endpoints. Register it through
/// <c>AddLaranetValidation(...)</c> rather than by hand.
/// </remarks>
public sealed class FluentValidationActionFilter : IActionFilter
{
    private readonly IServiceProvider services;

    /// <summary>
    /// Initializes a new instance of the
    /// <see cref="FluentValidationActionFilter"/> class.
    /// </summary>
    /// <param name="services">The container used to resolve validators.</param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="services"/> is <see langword="null"/>.
    /// </exception>
    public FluentValidationActionFilter(IServiceProvider services)
    {
        ArgumentNullException.ThrowIfNull(services);
        this.services = services;
    }

    /// <inheritdoc />
    public void OnActionExecuting(ActionExecutingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        foreach (var argument in context.ActionArguments.Values)
        {
            if (argument is null)
            {
                continue;
            }

            if (services.GetService(typeof(IValidator<>).MakeGenericType(argument.GetType()))
                is not IValidator validator)
            {
                continue;
            }

            var result = validator.Validate(new ValidationContext<object>(argument));

            if (result.IsValid)
            {
                continue;
            }

            AddErrors(context.ModelState, result);

            context.Result = new BadRequestObjectResult(
                new ValidationProblemDetails(context.ModelState));
        }
    }

    /// <inheritdoc />
    public void OnActionExecuted(ActionExecutedContext context)
    {
    }

    private static void AddErrors(
        Microsoft.AspNetCore.Mvc.ModelBinding.ModelStateDictionary modelState,
        ValidationResult result)
    {
        foreach (var error in result.Errors)
        {
            modelState.AddModelError(
                string.IsNullOrEmpty(error.PropertyName) ? string.Empty : error.PropertyName,
                error.ErrorMessage);
        }
    }
}
