using Laranet.Tests.Unit.DependencyInjection.Fixtures;
using Microsoft.Extensions.DependencyInjection;
using AlternateUserRepository = Laranet.Tests.Unit.DependencyInjection.Alternate.UserRepository;
using FixtureUserRepository = Laranet.Tests.Unit.DependencyInjection.Fixtures.UserRepository;

namespace Laranet.Tests.Unit.DependencyInjection;

public class LaranetServiceRegistrationExtensionsTests
{
    private static readonly Type[] SpecialFixtures =
    [
        typeof(AlternateUserRepository),
        typeof(SingletonService),
        typeof(FakeRepository),
        typeof(OrderValidatorService),
    ];

    [Fact]
    public void AddLaranet_ShouldRegisterConventionMatchesAsScoped()
    {
        var services = CreateServices();

        var repository = Assert.Single(
            services, descriptor => descriptor.ServiceType == typeof(IUserRepository));
        Assert.Equal(typeof(FixtureUserRepository), repository.ImplementationType);
        Assert.Equal(ServiceLifetime.Scoped, repository.Lifetime);

        var service = Assert.Single(
            services, descriptor => descriptor.ServiceType == typeof(IUserService));
        Assert.Equal(typeof(UserService), service.ImplementationType);
        Assert.Equal(ServiceLifetime.Scoped, service.Lifetime);

        using var provider = services.BuildServiceProvider(
            new ServiceProviderOptions { ValidateScopes = true });

        using var scope = provider.CreateScope();

        Assert.IsType<FixtureUserRepository>(
            scope.ServiceProvider.GetRequiredService<IUserRepository>());
        Assert.IsType<UserService>(
            scope.ServiceProvider.GetRequiredService<IUserService>());
    }

    [Fact]
    public void AddLaranet_ShouldBeIdempotentAcrossRepeatedCalls()
    {
        var services = CreateServices();
        services.AddLaranet(options => ExcludeSpecials(options));

        Assert.Single(services, descriptor => descriptor.ServiceType == typeof(IUserRepository));
        Assert.Single(services, descriptor => descriptor.ServiceType == typeof(IUserService));
    }

    [Fact]
    public void AddLaranet_ShouldNeverOverrideExplicitRegistrations()
    {
        var services = new ServiceCollection();
        services.AddScoped<IUserService, CustomUserService>();

        CreateServices(services);

        var descriptor = Assert.Single(
            services, candidate => candidate.ServiceType == typeof(IUserService));
        Assert.Equal(typeof(CustomUserService), descriptor.ImplementationType);
    }

    [Fact]
    public void AddLaranet_ShouldRespectScanSwitches()
    {
        var services = CreateServices(configure: options =>
        {
            options.ScanRepositories = false;
        });

        Assert.DoesNotContain(services, d => d.ServiceType == typeof(IUserRepository));
        Assert.Contains(services, d => d.ServiceType == typeof(IUserService));
    }

    [Fact]
    public void AddLaranet_ShouldExcludeTypesWithOptions()
    {
        var services = CreateServices(configure: options =>
            options.Exclude<FixtureUserRepository>());

        Assert.DoesNotContain(services, d => d.ServiceType == typeof(IUserRepository));
        Assert.Contains(services, d => d.ServiceType == typeof(IUserService));
    }

    [Fact]
    public void AddLaranet_ShouldFail_WhenMultipleImplementationsAreAmbiguous()
    {
        var exception = Assert.Throws<InvalidOperationException>(
            () => CreateServices(includeSpecial: [typeof(AlternateUserRepository)]));

        Assert.Contains("Multiple implementations", exception.Message, StringComparison.Ordinal);
        Assert.Contains(nameof(IUserRepository), exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AddLaranet_ShouldRegisterAllImplementations_WhenAllowed()
    {
        var services = CreateServices(
            configure: options => options.AllowMultipleImplementations = true,
            includeSpecial: [typeof(AlternateUserRepository)]);

        Assert.Equal(
            2,
            services.Count(descriptor => descriptor.ServiceType == typeof(IUserRepository)));
    }

    [Fact]
    public void AddLaranet_ShouldFail_WhenContractIsRegisteredAsSingleton()
    {
        var services = new ServiceCollection();
        services.AddSingleton<ISingletonService, SingletonService>();

        var exception = Assert.Throws<InvalidOperationException>(
            () => CreateServices(services, includeSpecial: [typeof(SingletonService)]));

        Assert.Contains("Singleton", exception.Message, StringComparison.Ordinal);
        Assert.Contains("captive dependency", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AddLaranet_ShouldNeverRegisterDbContextOrValidators()
    {
        var services = CreateServices(includeSpecial:
        [
            typeof(FakeRepository),
            typeof(OrderValidatorService),
        ]);

        Assert.DoesNotContain(services, d => d.ServiceType == typeof(IFakeRepository));
        Assert.DoesNotContain(services, d => d.ServiceType == typeof(IOrderValidatorService));
        Assert.DoesNotContain(services, d => d.ServiceType == typeof(IValidator<Order>));
    }

    private static IServiceCollection CreateServices(
        IServiceCollection? services = null,
        Action<LaranetDependencyInjectionOptions>? configure = null,
        params Type[] includeSpecial)
    {
        services ??= new ServiceCollection();

        services.AddLaranet(options =>
        {
            options.Assemblies = [typeof(FixtureUserRepository).Assembly];
            ExcludeSpecials(options, includeSpecial);
            configure?.Invoke(options);
        });

        return services;
    }

    private static void ExcludeSpecials(
        LaranetDependencyInjectionOptions options,
        params Type[] includeSpecial)
    {
        foreach (var type in SpecialFixtures.Except(includeSpecial))
        {
            options.Exclude(type);
        }
    }
}
