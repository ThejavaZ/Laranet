using System.Security.Claims;
using Laranet.Permission;
using Laranet.Permission.Authorization;
using Laranet.Permission.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using PermissionEntity = Laranet.Permission.Entities.Permission;

namespace Laranet.Tests.Unit.Permission;

public class PermissionAuthorizationTests
{
    [Fact]
    public void PermissionAttribute_ShouldExposePolicyName()
    {
        var attribute = new PermissionAttribute("students.view");

        Assert.Equal("students.view", attribute.Policy);
        Assert.True(attribute is IAuthorizeData);
    }

    [Fact]
    public async Task PolicyProvider_ShouldSynthesizePermissionPolicy()
    {
        var provider = CreateProvider(new PermissionOptions(), new AuthorizationOptions());

        var policy = await provider.GetPolicyAsync("students.view");

        Assert.NotNull(policy);
        Assert.Contains(policy.Requirements, requirement => requirement is PermissionRequirement
        {
            PermissionName: "students.view",
        });
    }

    [Fact]
    public async Task PolicyProvider_ShouldPreferExplicitPolicy()
    {
        var authorizationOptions = new AuthorizationOptions();
        authorizationOptions.AddPolicy("students.view", policy => policy.RequireRole("Explicit"));

        var provider = CreateProvider(new PermissionOptions(), authorizationOptions);

        var policy = await provider.GetPolicyAsync("students.view");

        Assert.NotNull(policy);
        Assert.DoesNotContain(policy.Requirements, requirement => requirement is PermissionRequirement);
        Assert.Contains(policy.Requirements, requirement => requirement is RolesAuthorizationRequirement);
    }

    [Fact]
    public async Task PolicyProvider_ShouldReturnNull_WhenConventionalPoliciesDisabled()
    {
        var provider = CreateProvider(
            new PermissionOptions { AllowConventionalPolicies = false },
            new AuthorizationOptions());

        Assert.Null(await provider.GetPolicyAsync("students.view"));
    }

    [Fact]
    public async Task AuthorizationHandler_ShouldSucceed_WhenUserHasEffectivePermission()
    {
        var principal = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, "user-1")],
            authenticationType: "Test"));
        var context = new AuthorizationHandlerContext(
            [new PermissionRequirement("students.view")],
            principal,
            resource: null);

        await new PermissionAuthorizationHandler(new FakePermissionService()).HandleAsync(context);

        Assert.True(context.HasSucceeded);
    }

    [Fact]
    public async Task AuthorizationHandler_ShouldNotSucceed_WhenUserHasNoIdentifier()
    {
        var context = new AuthorizationHandlerContext(
            [new PermissionRequirement("students.view")],
            new ClaimsPrincipal(new ClaimsIdentity()),
            resource: null);

        await new PermissionAuthorizationHandler(new FakePermissionService()).HandleAsync(context);

        Assert.False(context.HasSucceeded);
    }

    [Fact]
    public void AddLaranetPermissions_ShouldRegisterServicesWithExpectedLifetimes()
    {
        var services = new ServiceCollection();

        services.AddLaranetPermissions<FakePermissionDbContext>();

        var policyProviders = services
            .Where(d => d.ServiceType == typeof(IAuthorizationPolicyProvider))
            .ToArray();
        Assert.Contains(policyProviders, d =>
            d.ImplementationType == typeof(PermissionPolicyProvider) &&
            d.Lifetime == ServiceLifetime.Singleton);
        Assert.Contains(services, d =>
            d.ServiceType == typeof(IAuthorizationHandler) &&
            d.ImplementationType == typeof(PermissionAuthorizationHandler) &&
            d.Lifetime == ServiceLifetime.Scoped);
        Assert.Contains(services, d =>
            d.ServiceType == typeof(IPermissionStore) &&
            d.ImplementationType == typeof(EfCorePermissionStore<FakePermissionDbContext>) &&
            d.Lifetime == ServiceLifetime.Scoped);
        Assert.Contains(services, d =>
            d.ServiceType == typeof(IPermissionService) &&
            d.ImplementationType == typeof(PermissionService) &&
            d.Lifetime == ServiceLifetime.Scoped);
        Assert.Contains(services, d =>
            d.ServiceType == typeof(PermissionCache) &&
            d.Lifetime == ServiceLifetime.Singleton);
    }

    private static PermissionPolicyProvider CreateProvider(
        PermissionOptions permissionOptions,
        AuthorizationOptions authorizationOptions) =>
        new(
            Options.Create(authorizationOptions),
            Options.Create(permissionOptions));

    private sealed class FakePermissionService : IPermissionService
    {
        public Task<IReadOnlyList<PermissionEntity>> GetAllPermissionsAsync(
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<PermissionEntity>>([]);

        public Task<PermissionEntity> CreatePermissionAsync(
            string name, string? description = null, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task DeletePermissionAsync(
            string name, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task AssignToRoleAsync(
            string roleName, string permissionName, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task RevokeFromRoleAsync(
            string roleName, string permissionName, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task AssignToUserAsync(
            string userId, string permissionName, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task DenyToUserAsync(
            string userId, string permissionName, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task RevokeFromUserAsync(
            string userId, string permissionName, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<string>> GetEffectivePermissionsAsync(
            string userId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<string>>(["students.view"]);

        public Task<bool> HasPermissionAsync(
            string userId, string permissionName, CancellationToken cancellationToken = default) =>
            Task.FromResult(userId == "user-1" && permissionName == "students.view");
    }

    private sealed class FakePermissionDbContext(DbContextOptions<FakePermissionDbContext> options)
        : DbContext(options), IPermissionDbContext
    {
        public DbSet<PermissionEntity> Permissions => Set<PermissionEntity>();
        public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
        public DbSet<UserPermission> UserPermissions => Set<UserPermission>();
    }
}
