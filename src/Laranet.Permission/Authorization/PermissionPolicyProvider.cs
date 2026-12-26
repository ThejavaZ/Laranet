using Laranet.Permission.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;

namespace Laranet.Permission.Authorization;

/// <summary>
/// Synthesizes authorization policies from permission names when no explicit policy with
/// that name was registered. Explicit policies always win.
/// </summary>
/// <param name="authorizationOptions">Native ASP.NET Core authorization options.</param>
/// <param name="permissionOptions">Laranet permission options.</param>
public sealed class PermissionPolicyProvider(
    IOptions<AuthorizationOptions> authorizationOptions,
    IOptions<PermissionOptions> permissionOptions) : IAuthorizationPolicyProvider
{
    /// <inheritdoc />
    public Task<AuthorizationPolicy?> GetPolicyAsync(string policyName)
    {
        var explicitPolicy = authorizationOptions.Value.GetPolicy(policyName);

        if (explicitPolicy is not null)
        {
            return Task.FromResult<AuthorizationPolicy?>(explicitPolicy);
        }

        if (!permissionOptions.Value.AllowConventionalPolicies ||
            string.IsNullOrWhiteSpace(policyName))
        {
            return Task.FromResult<AuthorizationPolicy?>(null);
        }

        var policy = new AuthorizationPolicyBuilder()
            .RequireAuthenticatedUser()
            .AddRequirements(new PermissionRequirement(policyName))
            .Build();

        return Task.FromResult<AuthorizationPolicy?>(policy);
    }

    /// <inheritdoc />
    public Task<AuthorizationPolicy> GetDefaultPolicyAsync() =>
        Task.FromResult(
            authorizationOptions.Value.DefaultPolicy
            ?? new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

    /// <inheritdoc />
    public Task<AuthorizationPolicy?> GetFallbackPolicyAsync() =>
        Task.FromResult(authorizationOptions.Value.FallbackPolicy);
}
