using System.Security.Claims;
using Laranet.MultiTenancy;
using Laranet.MultiTenancy.Entities;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Laranet.Tests.Unit.MultiTenancy;

public class MultiTenancyUnitTests
{
    [Fact]
    public async Task ClaimTenantResolver_ShouldReadConfiguredClaim()
    {
        var services = new ServiceCollection();
        services.AddLaranetMultiTenancy(configure: options =>
            options.TenantClaimType = "org_id");
        await using var provider = services.BuildServiceProvider();

        var context = new DefaultHttpContext();
        context.User = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim("org_id", " tenant-a ")],
            "Test"));

        var resolver = provider.GetRequiredService<ITenantResolver>();
        var tenant = await resolver.ResolveAsync(context);

        Assert.Equal("tenant-a", tenant);
    }

    [Fact]
    public async Task ClaimTenantResolver_ShouldReturnNull_WithoutAuthenticatedClaim()
    {
        var services = new ServiceCollection();
        services.AddLaranetMultiTenancy();
        await using var provider = services.BuildServiceProvider();

        var resolver = provider.GetRequiredService<ITenantResolver>();
        Assert.Null(await resolver.ResolveAsync(new DefaultHttpContext()));
    }

    [Fact]
    public async Task HeaderTenantResolver_ShouldOnlyAcceptAllowedTenants()
    {
        var options = Options.Create(new MultiTenancyOptions
        {
            AllowedTenants = ["tenant-a"],
        });
        var resolver = new HeaderTenantResolver(options);

        var allowed = new DefaultHttpContext();
        allowed.Request.Headers["X-Tenant"] = "tenant-a";
        Assert.Equal("tenant-a", await resolver.ResolveAsync(allowed));

        var spoofed = new DefaultHttpContext();
        spoofed.Request.Headers["X-Tenant"] = "tenant-b";
        Assert.Null(await resolver.ResolveAsync(spoofed));

        Assert.Null(await resolver.ResolveAsync(new DefaultHttpContext()));
    }

    [Fact]
    public async Task Middleware_ShouldReturn401_WhenAnonymousAndRequireTenant()
    {
        var services = new ServiceCollection();
        services.AddLaranetMultiTenancy(configure: options => options.RequireTenant = true);
        await using var provider = services.BuildServiceProvider();

        var invoked = false;
        var middleware = new TenantResolutionMiddleware(
            _ =>
            {
                invoked = true;
                return Task.CompletedTask;
            },
            provider.GetRequiredService<ITenantResolver>(),
            provider.GetRequiredService<IOptions<MultiTenancyOptions>>(),
            provider.GetRequiredService<TenantContext>());

        var context = new DefaultHttpContext();
        await middleware.InvokeAsync(context);

        Assert.Equal(StatusCodes.Status401Unauthorized, context.Response.StatusCode);
        Assert.False(invoked);
    }

    [Fact]
    public async Task Middleware_ShouldReturn403_WhenAuthenticatedWithoutTenant()
    {
        var services = new ServiceCollection();
        services.AddLaranetMultiTenancy(configure: options => options.RequireTenant = true);
        await using var provider = services.BuildServiceProvider();

        var invoked = false;
        var middleware = new TenantResolutionMiddleware(
            _ =>
            {
                invoked = true;
                return Task.CompletedTask;
            },
            provider.GetRequiredService<ITenantResolver>(),
            provider.GetRequiredService<IOptions<MultiTenancyOptions>>(),
            provider.GetRequiredService<TenantContext>());

        var context = new DefaultHttpContext();
        context.User = new ClaimsPrincipal(new ClaimsIdentity("Test"));
        await middleware.InvokeAsync(context);

        Assert.Equal(StatusCodes.Status403Forbidden, context.Response.StatusCode);
        Assert.False(invoked);
    }

    [Fact]
    public async Task Middleware_ShouldPopulateScopedTenantContext()
    {
        var services = new ServiceCollection();
        services.AddLaranetMultiTenancy();
        await using var provider = services.BuildServiceProvider();

        using var scope = provider.CreateScope();
        var invoked = false;
        var middleware = new TenantResolutionMiddleware(
            _ =>
            {
                invoked = true;
                return Task.CompletedTask;
            },
            scope.ServiceProvider.GetRequiredService<ITenantResolver>(),
            scope.ServiceProvider.GetRequiredService<IOptions<MultiTenancyOptions>>(),
            scope.ServiceProvider.GetRequiredService<TenantContext>());

        var context = new DefaultHttpContext();
        context.User = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim("TenantId", "tenant-a")],
            "Test"));
        await middleware.InvokeAsync(context);

        Assert.True(invoked);
        Assert.Equal("tenant-a", scope.ServiceProvider.GetRequiredService<ITenantContext>().TenantId);
        Assert.True(scope.ServiceProvider.GetRequiredService<ITenantContext>().IsResolved);
    }

    [Fact]
    public void AddLaranetMultiTenancy_ShouldBindConfigurationAndRespectExplicitRegistrations()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["MultiTenancy:TenantClaimType"] = "org_id",
                ["MultiTenancy:RequireTenant"] = "true",
                ["MultiTenancy:IdentityScope"] = "PerTenant",
            })
            .Build();

        var services = new ServiceCollection();
        services.AddSingleton<ITenantResolver, HeaderTenantResolver>();
        services.AddLaranetMultiTenancy(configuration);
        using var provider = services.BuildServiceProvider();

        var options = provider.GetRequiredService<IOptions<MultiTenancyOptions>>().Value;
        Assert.Equal("org_id", options.TenantClaimType);
        Assert.True(options.RequireTenant);
        Assert.Equal(IdentityScope.PerTenant, options.IdentityScope);
        Assert.IsType<HeaderTenantResolver>(provider.GetRequiredService<ITenantResolver>());
    }

    [Fact]
    public async Task TenantService_ShouldCreateUpdateAndDeleteTenants()
    {
        var store = new InMemoryTenantStore();
        var service = new TenantService(store);

        var created = await service.CreateAsync("acme", " Acme ", "acme-co");
        Assert.Equal("acme", created.Id);
        Assert.Equal("Acme", created.Name);
        Assert.Equal("acme-co", created.Slug);
        Assert.True(created.IsActive);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.CreateAsync("acme", "Duplicate", null));
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.CreateAsync("other", "Other", "acme-co"));

        var updated = await service.UpdateAsync("acme", "Acme Corp", null, false);
        Assert.NotNull(updated);
        Assert.Equal("Acme Corp", updated.Name);
        Assert.Null(updated.Slug);
        Assert.False(updated.IsActive);

        Assert.Single(await service.ListAsync());
        Assert.Equal("Acme Corp", (await service.GetByIdAsync("acme"))?.Name);
        Assert.True(await service.DeleteAsync("acme"));
        Assert.False(await service.DeleteAsync("acme"));
        Assert.Empty(await service.ListAsync());
    }

    private sealed class InMemoryTenantStore : ITenantStore
    {
        private readonly Dictionary<string, Tenant> _tenants = new(StringComparer.Ordinal);

        public Task<IReadOnlyList<Tenant>> GetAllAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Tenant>>(_tenants.Values.ToArray());

        public Task<Tenant?> FindByIdAsync(string id, CancellationToken cancellationToken = default) =>
            Task.FromResult(_tenants.GetValueOrDefault(id));

        public Task<Tenant?> FindBySlugAsync(string slug, CancellationToken cancellationToken = default) =>
            Task.FromResult(_tenants.Values.FirstOrDefault(tenant =>
                string.Equals(tenant.Slug, slug, StringComparison.Ordinal)));

        public Task<Tenant> CreateAsync(Tenant tenant, CancellationToken cancellationToken = default)
        {
            _tenants.Add(tenant.Id, tenant);
            return Task.FromResult(tenant);
        }

        public Task<Tenant> UpdateAsync(Tenant tenant, CancellationToken cancellationToken = default) =>
            Task.FromResult(tenant);

        public Task DeleteAsync(Tenant tenant, CancellationToken cancellationToken = default)
        {
            _tenants.Remove(tenant.Id);
            return Task.CompletedTask;
        }
    }
}
