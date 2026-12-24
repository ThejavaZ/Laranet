using {{RootNamespace}}.App.Http.Contracts;
using {{RootNamespace}}.App.Http.Requests;
using {{RootNamespace}}.Common;
using {{RootNamespace}}.Services.Interfaces;
using Laranet.AspNetCore.Extensions;
using Laranet.Data.Pagination;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace {{RootNamespace}}.App.Http.Controllers;

/// <summary>
/// User endpoints. The controller receives the request, calls the service, and returns
/// a <see cref="UserResource"/> — no business rules here.
/// </summary>
/// <remarks>STUB — replace with the endpoints your domain needs.</remarks>
[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class UserController(IUserService users) : ControllerBase
{
    /// <summary>Lists users with search, sorting, and pagination.</summary>
    [HttpGet]
    public async Task<IActionResult> Index(
        [FromQuery] PagedQuery query,
        CancellationToken cancellationToken)
    {
        var result = await users.ListAsync(query, cancellationToken);
        var response = new PagedResult<UserResource>(
            result.Items.Select(UserResource.FromEntity).ToArray(),
            result.Page,
            result.PageSize,
            result.TotalCount);

        response.WritePaginationHeaders(Response);

        return Ok(response);
    }

    /// <summary>Returns one user by id.</summary>
    [HttpGet("{id}")]
    public async Task<IActionResult> Show(string id, CancellationToken cancellationToken)
    {
        var user = await users.GetByIdAsync(id, cancellationToken);

        return user is null ? NotFound() : Ok(UserResource.FromEntity(user));
    }

    /// <summary>Creates a user.</summary>
    [HttpPost]
    public async Task<IActionResult> Store(
        [FromBody] StoreUserRequest request,
        CancellationToken cancellationToken)
    {
        var user = await users.CreateAsync(
            request.Name,
            request.Email,
            cancellationToken);

        return CreatedAtAction(
            nameof(Show),
            new { id = user.Id },
            UserResource.FromEntity(user));
    }

    /// <summary>Updates a user.</summary>
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(
        string id,
        [FromBody] UpdateUserRequest request,
        CancellationToken cancellationToken)
    {
        var user = await users.UpdateAsync(
            id,
            request.Name,
            request.Email,
            request.Status,
            cancellationToken);

        return user is null ? NotFound() : Ok(UserResource.FromEntity(user));
    }

    /// <summary>Soft-deletes a user.</summary>
    [HttpDelete("{id}")]
    public async Task<IActionResult> Destroy(string id, CancellationToken cancellationToken)
    {
        return await users.DeleteAsync(id, cancellationToken)
            ? NoContent()
            : NotFound();
    }
}
