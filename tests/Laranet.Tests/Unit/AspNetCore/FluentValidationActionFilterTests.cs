using FluentValidation;
using Laranet.AspNetCore.Validation;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Laranet.Tests.Unit.AspNetCore;

public class FluentValidationActionFilterTests
{
    [Fact]
    public void OnActionExecuting_ShouldShortCircuit_WhenValidationFails()
    {
        using var services = BuildServices();
        var context = CreateContext(new TestRequest(Name: string.Empty));

        new FluentValidationActionFilter(services).OnActionExecuting(context);

        var result = Assert.IsType<BadRequestObjectResult>(context.Result);
        Assert.IsType<ValidationProblemDetails>(result.Value);
        Assert.False(context.ModelState.IsValid);
    }

    [Fact]
    public void OnActionExecuting_ShouldContinue_WhenValidationPasses()
    {
        using var services = BuildServices();
        var context = CreateContext(new TestRequest(Name: "Valid"));

        new FluentValidationActionFilter(services).OnActionExecuting(context);

        Assert.Null(context.Result);
        Assert.True(context.ModelState.IsValid);
    }

    [Fact]
    public void OnActionExecuting_ShouldContinue_WhenNoValidatorIsRegistered()
    {
        var services = new ServiceCollection().BuildServiceProvider();
        using (services)
        {
            var context = CreateContext(new TestRequest(Name: string.Empty));

            new FluentValidationActionFilter(services).OnActionExecuting(context);

            // An unvalidated argument is not this filter's business; it must not
            // reject the request or resolve a validator that does not exist.
            Assert.Null(context.Result);
        }
    }

    [Fact]
    public void AddLaranetValidation_ShouldRegisterValidatorsAndFilter()
    {
        var services = new ServiceCollection();

        services.AddLaranetValidation(typeof(FluentValidationActionFilterTests).Assembly);

        using var provider = services.BuildServiceProvider();

        Assert.NotNull(provider.GetService<IValidator<TestRequest>>());
        Assert.NotNull(provider.GetService<FluentValidationActionFilter>());
    }

    private static ServiceProvider BuildServices()
    {
        var services = new ServiceCollection();
        services.AddScoped<IValidator<TestRequest>, TestRequestValidator>();
        return services.BuildServiceProvider();
    }

    private static ActionExecutingContext CreateContext(object? argument)
    {
        var actionContext = new ActionContext(
            new DefaultHttpContext(),
            new RouteData(),
            new ActionDescriptor(),
            new ModelStateDictionary());

        var arguments = new Dictionary<string, object?>();

        if (argument is not null)
        {
            arguments["request"] = argument;
        }

        return new ActionExecutingContext(
            actionContext,
            Array.Empty<IFilterMetadata>(),
            arguments,
            new object());
    }

    public sealed record TestRequest(string Name);

    public sealed class TestRequestValidator : AbstractValidator<TestRequest>
    {
        public TestRequestValidator()
        {
            RuleFor(request => request.Name).NotEmpty();
        }
    }
}
