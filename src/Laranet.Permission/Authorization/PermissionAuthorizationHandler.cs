using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;

namespace Laranet.Permission.Authorization;

/// <summary>
/// Authorizes a <see cref="PermissionRequirement"/> using the current user's effective
/// permissions from <see cref="IPermissionService"/>.
/// </summary>
/// <param name="permissions">The permission service.</param>
public sealed class PermissionAuthorizationHandler(IPermissionService permissions)
    : AuthorizationHandler<PermissionRequirement>
{
    /// <inheritdoc />
    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        PermissionRequirement requirement)
    {
        var userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? context.User.FindFirstValue("sub");

        if (string.IsNullOrWhiteSpace(userId))
        {
            return;
        }

        var cancellationToken = context.Resource is HttpContext http
            ? http.RequestAborted
            : CancellationToken.None;

        if (await permissions.HasPermissionAsync(
                userId,
                requirement.PermissionName,
                cancellationToken))
        {
            context.Succeed(requirement);
        }
    }
}
