# ADR-0021: Offer an Optional Standardized HTTP Response Envelope

- **Status:** Accepted
- **Date:** 2026-12-25
- **Related:** [ADR-0005](0005-intentionally-empty-core.md),
  [ADR-0006](0006-toolkit-with-framework-tooling.md),
  [ADR-0010](0010-optional-http-convenience-layer.md),
  [ADR-0013](0013-admin-architecture-and-security.md),
  [Error handling guide](../../guides/error-handling.md),
  [Enhancements analysis](../../ROADMAP-FRAMEWORK-ENHANCEMENTS.md)

## Context and Problem Statement

Native ASP.NET Core responses are valid and idiomatic, but in a larger API the
consuming frontend sees several shapes: raw resources (`Ok(resource)`), a raw
`PagedResult<T>` plus `X-*` headers, `CreatedAtAction` bodies without a message, empty
204 responses, and three separate error producers (`ErrorHandlingMiddleware`,
`ValidationProblemDetails`, JWT challenge). `NexoSchool/StudentController.cs` shows
this mix directly.

The team proposes an opt-in, consistent HTTP contract:

```json
{
  "success": true,
  "code": 200,
  "message": "Students retrieved successfully.",
  "data": [ ... ],
  "meta": { "page": 1, "pageSize": 25, "totalCount": 1, "totalPages": 1,
            "hasPreviousPage": false, "hasNextPage": false },
  "errors": null
}
```

This conflicts with the existing position recorded in `AGENTS.md`, ADR-0005, ADR-0013,
`docs/guides/error-handling.md` ("Why there is no `Result<T>`"), and
`src/Laranet.AspNetCore/README.md` ("does not define a new response envelope"). It also
interacts with `Laranet.Http.HttpResult`, which is a client-side result wrapper
(ADR-0010), not a server envelope. A new ADR is required before changing that position.

## Decision Drivers

- Keep the native-first default: `Ok`, `ProblemDetails`, `PagedResult<T>`, and headers
  must continue working unchanged.
- Make the standardized contract strictly opt-in per endpoint or via an opt-in global
  filter; never force it on existing applications.
- Keep `Laranet.Data.Pagination.PagedResult<T>` as the only pagination result type.
- Guarantee that `code` always equals the real HTTP status code.
- Never emit a JSON body with HTTP 204.
- Keep `Laranet` core empty (ADR-0005) and avoid a domain `Result<T>`/`Error` type.

## Considered Options

- **Keep native responses only.** No new envelope, but repeated boilerplate and
  inconsistent frontend contract remain.
- **Put `ApiResponse<T>` and `Result<T>` in `Laranet` core.** Rejected: ADR-0005,
  AGENTS.md, and a long-term compatibility obligation for a transversal type.
- **Replace `ProblemDetails` globally with the new envelope.** Rejected: breaks RFC 7807
  conventions and existing clients.
- **Additive optional response helpers in `Laranet.AspNetCore` (or a dedicated
  `Laranet.AspNetCore.Responses` package), with native defaults preserved.** Chosen.

## Decision Outcome

Chosen option: **an opt-in HTTP transport contract implemented as additive APIs over
ASP.NET Core result types**, without altering existing public APIs.

### Contract and facades

```csharp
public sealed class ApiResponse<T>
{
    public bool Success { get; init; }
    public int Code { get; init; }
    public string? Message { get; init; }
    public T? Data { get; init; }
    public object? Meta { get; init; }
    public IDictionary<string, string[]>? Errors { get; init; }
}
```

```csharp
return LaranetResponse.Ok(resource, message: "Student retrieved successfully.");
return LaranetResponse.Created(resource, message: "Student created successfully.");
return LaranetResponse.Success("Student deleted successfully.");      // HTTP 200
return LaranetResponse.NoContent();                                    // HTTP 204, no body
return LaranetResponse.NotFound("Student not found.");
return LaranetResponse.Fail("Unable to process request.");
return LaranetResponse.Create(data, statusCode: 202, message: "...");
```

- `ApiResponse<T>` is serialization-only; `ApiResponseActionResultExtensions` adapts it
  to `IActionResult` and `ApiResponseHttpResultExtensions` adapts it to `IResult`
  (Minimal APIs). `LaranetResponse` for MVC and `LaranetResults` for Minimal APIs are
  thin facades, not a runtime base class requirement.
- A `PagedApiResponse<TItem>` (or equivalent factory) places `PagedResult<T>.Items` in
  `data` and its metadata in `meta`, while `WritePaginationHeaders` keeps emitting the
  `X-*` headers for backward compatibility. `PagedResult<T>` itself is untouched.
- `Code` is derived from the `ObjectResult.StatusCode` / `HttpContext.Response.StatusCode`
  that is actually emitted; it is never an independent value that can drift.
- `Created` and `CreatedAtAction` set HTTP 201 and the `Location` header.
- HTTP 204 emits no JSON body.
- Default validation errors remain native 400 `ValidationProblemDetails`; an opt-in
  filter/middleware may map exceptions and validation failures to the envelope, with
  422 as an opt-in status (not a global replacement).
- An optional `LaranetControllerBase : ControllerBase` exposes `Success`, `OkResponse`,
  `CreatedResponse`, `NotFoundResponse`, `ValidationErrorResponse`,
  `NoContentResponse`, and `PagedResponse` delegating to `LaranetResponse`. Names avoid
  hiding native `ControllerBase` members; the base class is never required and generates
  no CRUD behaviour.
- `AddLaranetResponses(...)` registers an opt-in MVC action filter
  (`LaranetValidationResponseFilter`) that maps native `ValidationProblemDetails` 400
  results to the envelope (422 by default). Global exception mapping remains with the
  application's `ErrorHandlingMiddleware`, which can optionally delegate to
  `LaranetResponse.Fail`.

### Relationship to prior decisions

This ADR **narrows** the "no `Result<T>`" position for an opt-in HTTP transport
contract only. It does **not** introduce a domain `Result<T>`/`Error` type in Core,
does not change ADR-0010's client-side `Laranet.Http.HttpResult`, does not replace
native `ProblemDetails` or `Ok`/`Results.*`, and does not affect the 1.0 API
compatibility baseline because all additions are additive.

### Package placement

Preferred: additive APIs in `Laranet.AspNetCore`, which already references
`Microsoft.AspNetCore.App` and `Laranet.Data`. If keeping the 1.0 `Laranet.AspNetCore`
surface strictly envelope-free is required during review, use a separate optional
`Laranet.AspNetCore.Responses` package instead. This choice is confirmed with ADR-0021
approval.

## Consequences

### Positive

- Consistent `data`/`meta`/`errors` contract for frontends that opt in, with predictable
  status codes and messages.
- No breaking change for existing endpoints, headers, or ProblemDetails consumers.
- Controllers stay thin without introducing a mandatory base class or hiding business
  rules.

### Negative

- Two response idioms coexist in the ecosystem; documentation must be explicit about
  when to use each.
- Additional public API surface in the 1.0 package (or one more package if split), with
  long-term maintenance obligations.
- Serialization of `meta` for paged responses needs dedicated tests to avoid duplicating
  `PagedResult<T>` inside `data`.

## Confirmation

Unit and integration tests verify the JSON contract, `code == HTTP status`, 204 empty
body, `Location` on 201, `meta` + `X-*` headers for paged responses, native
`ProblemDetails` coexistence, and opt-in 422 validation. Documentation in
`docs/guides/error-handling.md`, `docs/guides/pagination.md`, and the
`Laranet.AspNetCore` README is updated together with the implementation.
