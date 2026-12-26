using Laranet.Permission;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

namespace Microsoft.AspNetCore.Builder;

/// <summary>
/// Optional HTTP endpoints for managing roles and permissions and inspecting Identity
/// tables in read-only mode.
/// </summary>
public static class PermissionEndpointRouteBuilderExtensions
{
    /// <summary>
    /// Maps role and permission management endpoints under <c>/api</c>. All endpoints
    /// require an authenticated user; pass <paramref name="requiredPolicy"/> to restrict
    /// management to a specific authorization policy.
    /// </summary>
    /// <param name="endpoints">The endpoint route builder.</param>
    /// <param name="requiredPolicy">
    /// Optional additional authorization policy required for every mapped route.
    /// </param>
    /// <returns>The route group for further composition.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="endpoints"/> is <see langword="null"/>.
    /// </exception>
    public static RouteGroupBuilder MapLaranetPermissionEndpoints(
        this IEndpointRouteBuilder endpoints,
        string? requiredPolicy = null)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        var group = endpoints.MapGroup("/api").RequireAuthorization();

        if (!string.IsNullOrWhiteSpace(requiredPolicy))
        {
            group.RequireAuthorization(requiredPolicy);
        }

        group.MapGet("/permissions", async (
            [FromServices] IPermissionService permissions,
            CancellationToken cancellationToken) =>
            Results.Ok(await permissions.GetAllPermissionsAsync(cancellationToken)));

        group.MapPost("/permissions", async (
            CreatePermissionRequest request,
            [FromServices] IPermissionService permissions,
            CancellationToken cancellationToken) =>
        {
            var created = await permissions.CreatePermissionAsync(
                request.Name,
                request.Description,
                cancellationToken);

            return Results.Created($"/api/permissions/{created.Name}", created);
        });

        group.MapDelete("/permissions/{name}", async (
            string name,
            [FromServices] IPermissionService permissions,
            CancellationToken cancellationToken) =>
        {
            await permissions.DeletePermissionAsync(name, cancellationToken);
            return Results.NoContent();
        });

        group.MapGet("/roles", ([FromServices] RoleManager<IdentityRole> roles) =>
            Results.Ok(roles.Roles
                .OrderBy(role => role.Name)
                .Select(role => role.Name)
                .ToArray()));

        group.MapPost("/roles", async (
            CreateRoleRequest request,
            [FromServices] RoleManager<IdentityRole> roles) =>
        {
            var result = await roles.CreateAsync(new IdentityRole(request.Name.Trim()));

            return result.Succeeded
                ? Results.Created($"/api/roles/{request.Name.Trim()}", new { Name = request.Name.Trim() })
                : Results.BadRequest(result.Errors.Select(error => error.Description));
        });

        group.MapDelete("/roles/{name}", async (
            string name,
            [FromServices] RoleManager<IdentityRole> roles) =>
        {
            var role = await roles.FindByNameAsync(name);

            if (role is null)
            {
                return Results.NotFound();
            }

            var result = await roles.DeleteAsync(role);

            return result.Succeeded
                ? Results.NoContent()
                : Results.BadRequest(result.Errors.Select(error => error.Description));
        });

        group.MapGet("/roles/{roleName}/permissions", async (
            string roleName,
            [FromServices] RoleManager<IdentityRole> roles,
            [FromServices] IPermissionStore store,
            CancellationToken cancellationToken) =>
        {
            var role = await roles.FindByNameAsync(roleName);

            return role is null
                ? Results.NotFound()
                : Results.Ok(await store.GetRolePermissionNamesAsync(role.Id, cancellationToken));
        });

        group.MapPost("/roles/{roleName}/permissions/{permissionName}", async (
            string roleName,
            string permissionName,
            [FromServices] IPermissionService permissions,
            CancellationToken cancellationToken) =>
        {
            await permissions.AssignToRoleAsync(roleName, permissionName, cancellationToken);
            return Results.NoContent();
        });

        group.MapDelete("/roles/{roleName}/permissions/{permissionName}", async (
            string roleName,
            string permissionName,
            [FromServices] IPermissionService permissions,
            CancellationToken cancellationToken) =>
        {
            await permissions.RevokeFromRoleAsync(roleName, permissionName, cancellationToken);
            return Results.NoContent();
        });

        group.MapGet("/users/{userId}/permissions", async (
            string userId,
            [FromServices] IPermissionService permissions,
            CancellationToken cancellationToken) =>
            Results.Ok(await permissions.GetEffectivePermissionsAsync(userId, cancellationToken)));

        group.MapPost("/users/{userId}/permissions/{permissionName}", async (
            string userId,
            string permissionName,
            [FromServices] IPermissionService permissions,
            CancellationToken cancellationToken) =>
        {
            await permissions.AssignToUserAsync(userId, permissionName, cancellationToken);
            return Results.NoContent();
        });

        group.MapPost("/users/{userId}/permissions/{permissionName}/deny", async (
            string userId,
            string permissionName,
            [FromServices] IPermissionService permissions,
            CancellationToken cancellationToken) =>
        {
            await permissions.DenyToUserAsync(userId, permissionName, cancellationToken);
            return Results.NoContent();
        });

        group.MapDelete("/users/{userId}/permissions/{permissionName}", async (
            string userId,
            string permissionName,
            [FromServices] IPermissionService permissions,
            CancellationToken cancellationToken) =>
        {
            await permissions.RevokeFromUserAsync(userId, permissionName, cancellationToken);
            return Results.NoContent();
        });

        group.MapGet("/audit/identity", async (
            [FromServices] IPermissionInspectionService inspection,
            CancellationToken cancellationToken) =>
            Results.Ok(await inspection.GetSnapshotAsync(cancellationToken)));

        return group;
    }

    /// <summary>Request body for creating a permission.</summary>
    /// <param name="Name">The unique permission name.</param>
    /// <param name="Description">An optional description.</param>
    public sealed record CreatePermissionRequest(string Name, string? Description = null);

    /// <summary>Request body for creating an Identity role.</summary>
    /// <param name="Name">The unique role name.</param>
    public sealed record CreateRoleRequest(string Name);
}
