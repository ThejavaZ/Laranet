using System.Text.Json;
using Laranet.AspNetCore.Responses;
using Laranet.Data.Pagination;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Laranet.Tests.Unit.AspNetCore;

public class LaranetResponseTests
{
    [Fact]
    public void Ok_ShouldReturnEnvelopeWithMatchingStatus()
    {
        var result = Assert.IsType<ObjectResult>(LaranetResponse.Ok("payload", "Retrieved."));

        Assert.Equal(200, result.StatusCode);

        var envelope = Assert.IsType<ApiResponse<string>>(result.Value);
        Assert.True(envelope.Success);
        Assert.Equal(200, envelope.Code);
        Assert.Equal("Retrieved.", envelope.Message);
        Assert.Equal("payload", envelope.Data);
        Assert.Null(envelope.Errors);
    }

    [Fact]
    public void Created_ShouldSetLocationAndStatus201()
    {
        var result = Assert.IsType<CreatedResult>(
            LaranetResponse.Created(42, "Created.", "/api/students/42"));

        Assert.Equal(201, result.StatusCode);
        Assert.Equal("/api/students/42", result.Location);

        var envelope = Assert.IsType<ApiResponse<int>>(result.Value);
        Assert.Equal(201, envelope.Code);
        Assert.Equal(42, envelope.Data);
    }

    [Fact]
    public void CreatedAtAction_ShouldCarryEnvelopeAndActionName()
    {
        var result = Assert.IsType<CreatedAtActionResult>(
            LaranetResponse.CreatedAtAction("Show", new { id = 7 }, "resource"));

        Assert.Equal(201, result.StatusCode);
        Assert.Equal("Show", result.ActionName);

        var envelope = Assert.IsType<ApiResponse<string>>(result.Value);
        Assert.Equal(201, envelope.Code);
        Assert.Equal("resource", envelope.Data);
    }

    [Fact]
    public void Success_ShouldReturn200WithMessageAndNoData()
    {
        var result = Assert.IsType<ObjectResult>(LaranetResponse.Success("Student deleted successfully."));

        Assert.Equal(200, result.StatusCode);

        var envelope = Assert.IsType<ApiResponse<object?>>(result.Value);
        Assert.True(envelope.Success);
        Assert.Equal(200, envelope.Code);
        Assert.Equal("Student deleted successfully.", envelope.Message);
        Assert.Null(envelope.Data);
    }

    [Fact]
    public async Task NoContent_ShouldEmit204WithoutBody()
    {
        var result = LaranetResponse.NoContent();
        Assert.IsType<NoContentResult>(result);

        var context = CreateHttpContext();
        await ExecuteActionResultAsync(result, context);

        Assert.Equal(204, context.Response.StatusCode);
        Assert.Equal(0, context.Response.Body.Length);
    }

    [Theory]
    [InlineData(404, "Student not found.")]
    [InlineData(400, "The request failed.")]
    public void ErrorHelpers_ShouldSetFailureEnvelopeWithMatchingStatus(int status, string message)
    {
        var result = Assert.IsType<ObjectResult>(
            status == 404 ? LaranetResponse.NotFound(message) : LaranetResponse.Fail(message, status));

        Assert.Equal(status, result.StatusCode);

        var envelope = Assert.IsType<ApiResponse<object?>>(result.Value);
        Assert.False(envelope.Success);
        Assert.Equal(status, envelope.Code);
        Assert.Equal(message, envelope.Message);
    }

    [Fact]
    public void Validation_ShouldReturn422WithErrors()
    {
        var errors = new Dictionary<string, string[]> { ["Email"] = ["The email field is required."] };
        var result = Assert.IsType<ObjectResult>(LaranetResponse.Validation(errors));

        Assert.Equal(422, result.StatusCode);

        var envelope = Assert.IsType<ApiResponse<object?>>(result.Value);
        Assert.False(envelope.Success);
        Assert.Equal(422, envelope.Code);
        Assert.Same(errors, envelope.Errors);
    }

    [Fact]
    public void Create_ShouldHonourCustomStatus()
    {
        var result = Assert.IsType<ObjectResult>(LaranetResponse.Create("queued", 202, "Processing started."));

        Assert.Equal(202, result.StatusCode);

        var envelope = Assert.IsType<ApiResponse<string>>(result.Value);
        Assert.True(envelope.Success);
        Assert.Equal(202, envelope.Code);
        Assert.Equal("Processing started.", envelope.Message);
    }

    [Fact]
    public void Paged_ShouldWriteHeadersAndFlattenMeta()
    {
        var page = new PagedResult<int>([11, 12], page: 2, pageSize: 2, totalCount: 10);
        var context = CreateHttpContext();

        var result = Assert.IsType<ObjectResult>(LaranetResponse.Paged(page, context.Response, "Students retrieved."));

        Assert.Equal(200, result.StatusCode);
        Assert.Equal("10", context.Response.Headers["X-Total-Count"]);
        Assert.Equal("2", context.Response.Headers["X-Page"]);
        Assert.Equal("2", context.Response.Headers["X-Page-Size"]);
        Assert.Equal("5", context.Response.Headers["X-Total-Pages"]);

        var envelope = Assert.IsType<PagedApiResponse<int>>(result.Value);
        Assert.Equal([11, 12], envelope.Data);
        Assert.Equal("Students retrieved.", envelope.Message);

        var meta = Assert.IsType<PagedResponseMeta>(envelope.Meta);
        Assert.Equal(2, meta.Page);
        Assert.Equal(2, meta.PageSize);
        Assert.Equal(10, meta.TotalCount);
        Assert.Equal(5, meta.TotalPages);
        Assert.True(meta.HasPreviousPage);
        Assert.True(meta.HasNextPage);
    }

    [Fact]
    public async Task LaranetResults_ShouldSerializeCamelCaseContract()
    {
        var result = LaranetResults.Ok(new StudentDto(1, "Javier"), "Retrieved.");
        var context = CreateHttpContext();

        await result.ExecuteAsync(context);

        Assert.Equal(200, context.Response.StatusCode);

        using var document = JsonDocument.Parse(((MemoryStream)context.Response.Body).ToArray());
        var root = document.RootElement;
        Assert.True(root.GetProperty("success").GetBoolean());
        Assert.Equal(200, root.GetProperty("code").GetInt32());
        Assert.Equal("Retrieved.", root.GetProperty("message").GetString());
        Assert.Equal(1, root.GetProperty("data").GetProperty("id").GetInt32());
        Assert.Equal("Javier", root.GetProperty("data").GetProperty("name").GetString());
        Assert.Equal(JsonValueKind.Null, root.GetProperty("errors").ValueKind);
    }

    [Fact]
    public async Task LaranetResults_NoContent_ShouldEmitEmpty204()
    {
        var context = CreateHttpContext();

        await LaranetResults.NoContent().ExecuteAsync(context);

        Assert.Equal(204, context.Response.StatusCode);
        Assert.Equal(0, context.Response.Body.Length);
    }

    [Fact]
    public async Task LaranetResults_Created_ShouldSetLocation()
    {
        var context = CreateHttpContext();

        await LaranetResults.Created(new StudentDto(3, "Ana"), "/api/students/3").ExecuteAsync(context);

        Assert.Equal(201, context.Response.StatusCode);
        Assert.Equal("/api/students/3", context.Response.Headers.Location);
    }

    [Fact]
    public async Task LaranetResults_Paged_ShouldWriteHeadersAndMeta()
    {
        var page = new PagedResult<int>([1], page: 1, pageSize: 1, totalCount: 3);
        var context = CreateHttpContext();

        await LaranetResults.Paged(page, context).ExecuteAsync(context);

        Assert.Equal("3", context.Response.Headers["X-Total-Count"]);
        using var document = JsonDocument.Parse(((MemoryStream)context.Response.Body).ToArray());
        Assert.Equal(1, document.RootElement.GetProperty("data").GetArrayLength());
        Assert.Equal(1, document.RootElement.GetProperty("meta").GetProperty("page").GetInt32());
        Assert.Equal(3, document.RootElement.GetProperty("meta").GetProperty("totalCount").GetInt32());
    }

    [Fact]
    public void ControllerBaseHelpers_ShouldDelegateToResponseFacade()
    {
        var controller = new TestController();
        var page = new PagedResult<int>([1], 1, 10, 1);

        Assert.Equal(200, Assert.IsType<ObjectResult>(controller.CallOk("data")).StatusCode);
        Assert.Equal(201, Assert.IsType<ObjectResult>(controller.CallCreated("data")).StatusCode);
        Assert.Equal(404, Assert.IsType<ObjectResult>(controller.CallNotFound("missing")).StatusCode);
        Assert.Equal(422, Assert.IsType<ObjectResult>(controller.CallValidation(
            new Dictionary<string, string[]> { ["Name"] = ["Required"] })).StatusCode);
        Assert.IsType<NoContentResult>(controller.CallNoContent());
        Assert.Equal(200, Assert.IsType<ObjectResult>(controller.CallSuccess("Done")).StatusCode);
        Assert.IsType<PagedApiResponse<int>>(
            Assert.IsType<ObjectResult>(controller.CallPaged(page)).Value);
    }

    private static DefaultHttpContext CreateHttpContext()
    {
        var context = new DefaultHttpContext
        {
            RequestServices = new ServiceCollection().AddLogging().BuildServiceProvider(),
        };
        context.Response.Body = new MemoryStream();
        return context;
    }

    private static Task ExecuteActionResultAsync(IActionResult result, HttpContext context)
    {
        var actionContext = new ActionContext(
            context,
            new Microsoft.AspNetCore.Routing.RouteData(),
            new Microsoft.AspNetCore.Mvc.Abstractions.ActionDescriptor(),
            new Microsoft.AspNetCore.Mvc.ModelBinding.ModelStateDictionary());

        return result.ExecuteResultAsync(actionContext);
    }

    private sealed record StudentDto(int Id, string Name);

    private sealed class TestController : LaranetControllerBase
    {
        public IActionResult CallOk<T>(T data) => OkResponse(data);
        public IActionResult CallCreated<T>(T data) => CreatedResponse(data);
        public IActionResult CallNotFound(string? message) => NotFoundResponse(message);
        public IActionResult CallValidation(IDictionary<string, string[]> errors) =>
            ValidationErrorResponse(errors);
        public IActionResult CallNoContent() => NoContentResponse();
        public IActionResult CallSuccess(string? message) => Success(message);
        public IActionResult CallPaged<T>(PagedResult<T> result) => PagedResponse(result);
    }
}
