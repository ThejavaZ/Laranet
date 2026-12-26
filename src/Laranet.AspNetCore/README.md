# Laranet.AspNetCore

ASP.NET Core integration for `Laranet.Data` pagination and optional standardized HTTP
responses.

Pagination metadata is exposed through standard HTTP headers and the JSON body remains
the native `PagedResult<T>` shape unless a developer opts into the standardized response
envelope (ADR-0021). Native `Ok`, `Results.*`, `ProblemDetails`, and
`ValidationProblemDetails` are never changed.

## Installation

```bash
dotnet add package Laranet.AspNetCore
```

## Usage

### Minimal APIs

```csharp
using Laranet.AspNetCore.Extensions;
using Laranet.EntityFrameworkCore.Extensions;

app.MapGet("/products", async (
    int page,
    int pageSize,
    AppDbContext db,
    CancellationToken cancellationToken) =>
{
    var result = await db.Products
        .OrderBy(product => product.Id)
        .PaginateAsync(
            page,
            pageSize,
            cancellationToken: cancellationToken);

    return result.ToHttpResult();
});
```

`ToHttpResult` writes the paginated result as JSON and adds the pagination headers to
the response.

### MVC controllers

```csharp
using Laranet.AspNetCore.Extensions;
using Laranet.EntityFrameworkCore.Extensions;

[HttpGet]
public async Task<IActionResult> Get(
    int page = 1,
    int pageSize = 15,
    CancellationToken cancellationToken = default)
{
    var result = await _db.Products
        .OrderBy(product => product.Id)
        .PaginateAsync(
            page,
            pageSize,
            cancellationToken: cancellationToken);

    result.WritePaginationHeaders(Response);

    return Ok(result);
}
```

`WritePaginationHeaders` can be used in any ASP.NET Core code path where an
`HttpResponse` is available.

## Pagination headers

| Header          | Meaning                              |
| --------------- | ------------------------------------ |
| `X-Total-Count` | Total number of items.               |
| `X-Page`        | Current page number.                 |
| `X-Page-Size`   | Effective page size after clamping.  |
| `X-Total-Pages` | Total number of available pages.     |

The JSON body keeps the `PagedResult<T>` properties: `items`, `page`, `pageSize`,
`totalCount`, `totalPages`, `hasPreviousPage`, and `hasNextPage`.

## Standardized responses (optional)

Opt into an envelope with `success`, `code`, `message`, `data`, `meta`, and `errors`:

```csharp
using Laranet.AspNetCore.Responses;

return LaranetResponse.Ok(resource, message: "Student retrieved successfully.");
return LaranetResponse.Created(resource, message: "Student created successfully.");
return LaranetResponse.Success("Student deleted successfully."); // HTTP 200
return LaranetResponse.NoContent();                               // HTTP 204, no body
return LaranetResponse.NotFound("Student not found.");
return LaranetResponse.Fail("Unable to process request.");
return LaranetResponse.Validation(errors);                        // HTTP 422
return LaranetResponse.Paged(pagedResult, Response);              // data + meta + X-* headers
```

Minimal API endpoints can use `LaranetResults` with the same helpers, or extend
`LaranetControllerBase` (optional) for protected methods such as `Success`,
`OkResponse`, `CreatedResponse`, `NotFoundResponse`, `ValidationErrorResponse`,
`NoContentResponse`, and `PagedResponse`.

`ApiResponse<T>` carries `Code` derived from the emitted HTTP status, so the JSON field
and the real status code cannot drift. HTTP 204 never emits a body. `PagedResult<T>` is
unchanged: `PagedApiResponse<T>` places `Items` in `data` and its metadata in `meta`
while preserving the `X-*` headers.

To map ASP.NET Core's automatic 400 `ValidationProblemDetails` to the envelope with 422:

```csharp
builder.Services.AddLaranetResponses(options =>
{
    options.MapValidationErrors = true;
    options.ValidationStatusCode = StatusCodes.Status422UnprocessableEntity;
});
```

Validation mapping is disabled by default; native 400 responses keep working. See
[ADR-0021](../../docs/architecture/decisions/0021-optional-http-response-envelope.md).

## Requirements

- .NET 10
- ASP.NET Core 10.x

## License

Laranet is licensed under the [MIT License](https://github.com/TheJavaZ/Laranet/blob/main/LICENSE).
