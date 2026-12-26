using Laranet.Tests.Unit.DependencyInjection.Fixtures;
using Microsoft.Extensions.DependencyInjection;
using AlternateStudentRepository = Laranet.Tests.Unit.DependencyInjection.Alternate.StudentRepository;
using FixtureStudentRepository = Laranet.Tests.Unit.DependencyInjection.Fixtures.StudentRepository;

namespace Laranet.Tests.Unit.DependencyInjection;

public class LaranetServiceRegistrationExtensionsTests
{
    private static readonly Type[] SpecialFixtures =
    [
        typeof(AlternateStudentRepository),
        typeof(SingletonService),
        typeof(FakeRepository),
        typeof(OrderValidatorService),
    ];

    [Fact]
    public void AddLaranet_ShouldRegisterConventionMatchesAsScoped()
    {
        var services = CreateServices();

        var repository = Assert.Single(
            services, descriptor => descriptor.ServiceType == typeof(IStudentRepository));
        Assert.Equal(typeof(FixtureStudentRepository), repository.ImplementationType);
        Assert.Equal(ServiceLifetime.Scoped, repository.Lifetime);

        var service = Assert.Single(
            services, descriptor => descriptor.ServiceType == typeof(IStudentService));
        Assert.Equal(typeof(StudentService), service.ImplementationType);
        Assert.Equal(ServiceLifetime.Scoped, service.Lifetime);

        using var provider = services.BuildServiceProvider(
            new ServiceProviderOptions { ValidateScopes = true });

        using var scope = provider.CreateScope();

        Assert.IsType<FixtureStudentRepository>(
            scope.ServiceProvider.GetRequiredService<IStudentRepository>());
        Assert.IsType<StudentService>(
            scope.ServiceProvider.GetRequiredService<IStudentService>());
    }

    [Fact]
    public void AddLaranet_ShouldBeIdempotentAcrossRepeatedCalls()
    {
        var services = CreateServices();
        services.AddLaranet(options => ExcludeSpecials(options));

        Assert.Single(services, descriptor => descriptor.ServiceType == typeof(IStudentRepository));
        Assert.Single(services, descriptor => descriptor.ServiceType == typeof(IStudentService));
    }

    [Fact]
    public void AddLaranet_ShouldNeverOverrideExplicitRegistrations()
    {
        var services = new ServiceCollection();
        services.AddScoped<IStudentService, CustomStudentService>();

        CreateServices(services);

        var descriptor = Assert.Single(
            services, candidate => candidate.ServiceType == typeof(IStudentService));
        Assert.Equal(typeof(CustomStudentService), descriptor.ImplementationType);
    }

    [Fact]
    public void AddLaranet_ShouldRespectScanSwitches()
    {
        var services = CreateServices(configure: options =>
        {
            options.ScanRepositories = false;
        });

        Assert.DoesNotContain(services, d => d.ServiceType == typeof(IStudentRepository));
        Assert.Contains(services, d => d.ServiceType == typeof(IStudentService));
    }

    [Fact]
    public void AddLaranet_ShouldExcludeTypesWithOptions()
    {
        var services = CreateServices(configure: options =>
            options.Exclude<FixtureStudentRepository>());

        Assert.DoesNotContain(services, d => d.ServiceType == typeof(IStudentRepository));
        Assert.Contains(services, d => d.ServiceType == typeof(IStudentService));
    }

    [Fact]
    public void AddLaranet_ShouldFail_WhenMultipleImplementationsAreAmbiguous()
    {
        var exception = Assert.Throws<InvalidOperationException>(
            () => CreateServices(includeSpecial: [typeof(AlternateStudentRepository)]));

        Assert.Contains("Multiple implementations", exception.Message, StringComparison.Ordinal);
        Assert.Contains(nameof(IStudentRepository), exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AddLaranet_ShouldRegisterAllImplementations_WhenAllowed()
    {
        var services = CreateServices(
            configure: options => options.AllowMultipleImplementations = true,
            includeSpecial: [typeof(AlternateStudentRepository)]);

        Assert.Equal(
            2,
            services.Count(descriptor => descriptor.ServiceType == typeof(IStudentRepository)));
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
            options.Assemblies = [typeof(FixtureStudentRepository).Assembly];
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
