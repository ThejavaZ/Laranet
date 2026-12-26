using Laranet.AspNetCore.Responses;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Laranet.Tests.Unit.AspNetCore;

public class LaranetResponseFilterTests
{
    [Fact]
    public void AddLaranetResponses_ShouldRegisterOptionsAndFilterWithoutMappingByDefault()
    {
        var services = new ServiceCollection();

        services.AddLaranetResponses();

        using var provider = services.BuildServiceProvider();
        var options = provider.GetRequiredService<IOptions<LaranetResponseOptions>>().Value;

        Assert.False(options.MapValidationErrors);
        Assert.Equal(StatusCodes.Status422UnprocessableEntity, options.ValidationStatusCode);
        Assert.Contains(
            services,
            descriptor => descriptor.ImplementationType?.Name == "LaranetValidationResponseFilter");
    }

    [Fact]
    public void Filter_ShouldLeaveNativeProblemDetails_WhenMappingIsDisabled()
    {
        var context = CreateContext(new ValidationProblemDetails());

        CreateFilter(new LaranetResponseOptions()).OnActionExecuted(context);

        var result = Assert.IsType<BadRequestObjectResult>(context.Result);
        Assert.IsType<ValidationProblemDetails>(result.Value);
    }

    [Fact]
    public void Filter_ShouldMapValidationProblemDetailsToEnvelope_WhenEnabled()
    {
        var problem = new ValidationProblemDetails(
            new Dictionary<string, string[]> { ["Email"] = ["Required"] });
        var context = CreateContext(problem);

        CreateFilter(new LaranetResponseOptions { MapValidationErrors = true })
            .OnActionExecuted(context);

        var result = Assert.IsType<ObjectResult>(context.Result);
        Assert.Equal(422, result.StatusCode);

        var envelope = Assert.IsType<ApiResponse<object?>>(result.Value);
        Assert.False(envelope.Success);
        Assert.Equal(422, envelope.Code);
        Assert.Contains("Email", envelope.Errors!.Keys);
    }

    [Fact]
    public void Filter_ShouldHonourCustomValidationStatus()
    {
        var context = CreateContext(new ValidationProblemDetails());

        CreateFilter(new LaranetResponseOptions
        {
            MapValidationErrors = true,
            ValidationStatusCode = StatusCodes.Status400BadRequest,
        }).OnActionExecuted(context);

        var result = Assert.IsType<ObjectResult>(context.Result);
        Assert.Equal(400, result.StatusCode);
    }

    [Fact]
    public void Filter_ShouldNotRewriteNonValidationBadRequests()
    {
        var context = CreateContext("plain bad request");

        CreateFilter(new LaranetResponseOptions { MapValidationErrors = true })
            .OnActionExecuted(context);

        var result = Assert.IsType<BadRequestObjectResult>(context.Result);
        Assert.Equal("plain bad request", result.Value);
    }

    private static LaranetValidationResponseFilter CreateFilter(LaranetResponseOptions options) =>
        new(Microsoft.Extensions.Options.Options.Create(options));

    private static ActionExecutedContext CreateContext(object resultValue)
    {
        var httpContext = new DefaultHttpContext();
        var actionContext = new ActionContext(
            httpContext,
            new RouteData(),
            new ActionDescriptor(),
            new ModelStateDictionary());

        return new ActionExecutedContext(
            actionContext,
            [],
            new object())
        {
            Result = new BadRequestObjectResult(resultValue),
        };
    }
}
