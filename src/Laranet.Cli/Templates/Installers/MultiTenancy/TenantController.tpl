using {{Namespace}}.App.Http.Contracts;
using {{Namespace}}.App.Http.Requests;
using Laranet.MultiTenancy;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace {{Namespace}}.App.Http.Controllers;

/// <summary>
/// Tenant catalog CRUD for API clients. Rules live in <see cref="ITenantService"/>;
/// this controller only translates HTTP into service calls.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class TenantController(ITenantService tenants) : ControllerBase
{
    /// <summary>Lists every tenant.</summary>
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken) =>
        Ok((await tenants.ListAsync(cancellationToken))
            .Select(TenantResource.FromEntity)
            .ToArray());

    /// <summary>Returns one tenant by identifier.</summary>
    [HttpGet("{id}")]
    public async Task<IActionResult> Show(string id, CancellationToken cancellationToken)
    {
        var tenant = await tenants.GetByIdAsync(id, cancellationToken);

        return tenant is null ? NotFound() : Ok(TenantResource.FromEntity(tenant));
    }

    /// <summary>Creates a tenant.</summary>
    [HttpPost]
    public async Task<IActionResult> Store(
        [FromBody] StoreTenantRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var tenant = await tenants.CreateAsync(
                request.Id,
                request.Name,
                request.Slug,
                cancellationToken);

            return CreatedAtAction(
                nameof(Show),
                new { id = tenant.Id },
                TenantResource.FromEntity(tenant));
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(new { error = exception.Message });
        }
    }

    /// <summary>Updates a tenant.</summary>
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(
        string id,
        [FromBody] UpdateTenantRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var tenant = await tenants.UpdateAsync(
                id,
                request.Name,
                request.Slug,
                request.IsActive,
                cancellationToken);

            return tenant is null
                ? NotFound()
                : Ok(TenantResource.FromEntity(tenant));
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(new { error = exception.Message });
        }
    }

    /// <summary>Deletes a tenant.</summary>
    [HttpDelete("{id}")]
    public async Task<IActionResult> Destroy(
        string id,
        CancellationToken cancellationToken) =>
        await tenants.DeleteAsync(id, cancellationToken)
            ? NoContent()
            : NotFound();
}
