using Laranet.EntityFrameworkCore.Conventions;
using Laranet.EntityFrameworkCore.Extensions;
using Laranet.MultiTenancy;
using Laranet.MultiTenancy.Entities;
using Laranet.Tests.Integration.Data.TestSupport;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using MySql.Data.MySqlClient;
using Npgsql;

namespace Laranet.Tests.Integration.MultiTenancy;

/// <summary>
/// Verifies tenant query filter composition, soft-delete composition, save-time validation,
/// and the tenant catalog across all supported EF Core providers.
/// </summary>
public class MultiTenancyIntegrationTests
{
    [Theory]
    [MemberData(nameof(ProviderTestData.Providers), MemberType = typeof(ProviderTestData))]
    public async Task Query_ShouldComposeTenantAndSoftDeleteFilters(DataTestProvider provider)
    {
        await using var database = await MultiTenancyContextFactory.CreateAsync(
            provider,
            new TestTenantContext("tenant-a"));

        var visible = await database.Context.Documents.ToArrayAsync();

        Assert.Single(visible);
        Assert.Equal("A active", visible[0].Name);
    }

    [Fact]
    public async Task IgnoreQueryFilters_ShouldBypassBothTenantAndSoftDeleteFilters()
    {
        await using var database = await MultiTenancyContextFactory.CreateAsync(
            DataTestProvider.Sqlite,
            new TestTenantContext("tenant-a"));

        var all = await database.Context.Documents.IgnoreQueryFilters().ToArrayAsync();

        Assert.Equal(3, all.Length);
    }

    [Fact]
    public async Task Query_ShouldSupportCompanyIdAliasAndLeaveSharedEntitiesUnscoped()
    {
        await using var database = await MultiTenancyContextFactory.CreateAsync(
            DataTestProvider.Sqlite,
            new TestTenantContext("tenant-a"));

        var companyRecords = await database.Context.CompanyRecords.ToArrayAsync();
        var shared = await database.Context.SharedRecords.ToArrayAsync();

        Assert.Single(companyRecords);
        Assert.Equal("A company", companyRecords[0].Name);
        Assert.Equal(2, shared.Length);
    }

    [Fact]
    public async Task SaveChanges_ShouldRejectCrossTenantWrites()
    {
        await using var database = await MultiTenancyContextFactory.CreateAsync(
            DataTestProvider.Sqlite,
            new TestTenantContext("tenant-a"));

        database.Context.Documents.Add(new TenantDocument
        {
            Name = "Intruder",
            TenantId = "tenant-b",
        });

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            database.Context.SaveChangesAsync());

        Assert.Contains("tenant-b", exception.Message);
        Assert.Contains("tenant-a", exception.Message);
    }

    [Fact]
    public async Task SaveChanges_ShouldStampNewEntities_WhenEnabled()
    {
        var context = new TestTenantContext("tenant-a");
        await using var database = await MultiTenancyContextFactory.CreateAsync(
            DataTestProvider.Sqlite,
            context,
            new MultiTenancyOptions { StampNewEntities = true });

        var document = new TenantDocument { Name = "Stamped" };
        database.Context.Documents.Add(document);
        await database.Context.SaveChangesAsync();

        Assert.Equal("tenant-a", document.TenantId);
    }

    [Fact]
    public async Task SaveChanges_ShouldRejectWrites_WhenTenantIsUnresolved()
    {
        await using var database = await MultiTenancyContextFactory.CreateAsync(
            DataTestProvider.Sqlite,
            new TestTenantContext(null));

        database.Context.Documents.Add(new TenantDocument
        {
            Name = "Orphan",
            TenantId = "tenant-a",
        });

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            database.Context.SaveChangesAsync());
    }

    [Fact]
    public async Task DiRegistration_ShouldActivateQueryFiltersAndSaveInterceptor()
    {
        var connection = new Microsoft.Data.Sqlite.SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var _ = connection;

        var tenantContext = new TestTenantContext("tenant-a");
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddLaranetMultiTenancy();
        services.AddSingleton<ITenantContext>(tenantContext);
        services.AddSingleton<ITenantContextAccessor>(new TestTenantContextAccessor(tenantContext));
        services.AddDbContext<TenantTestContext>(options => options.UseSqlite(connection));
        services.AddLaranetMultiTenancyEntityFrameworkCore<TenantTestContext>();
        await using var provider = services.BuildServiceProvider();

        using var scope = provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TenantTestContext>();
        await db.Database.EnsureCreatedAsync();

        db.Documents.Add(new TenantDocument { Name = "A active", TenantId = "tenant-a" });
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        await db.Database.ExecuteSqlRawAsync(
            "INSERT INTO Documents (Name, TenantId, IsDeleted, DeletedAt) " +
            "VALUES ('B active', 'tenant-b', 0, NULL)");

        var visible = await db.Documents.ToArrayAsync();
        Assert.Single(visible);
        Assert.Equal("A active", visible[0].Name);

        db.Documents.Add(new TenantDocument { Name = "Intruder", TenantId = "tenant-b" });
        await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync());
    }

    [Fact]
    public async Task TenantStoreAndService_ShouldManageCatalog()
    {
        await using var database = await MultiTenancyContextFactory.CreateAsync(
            DataTestProvider.Sqlite,
            new TestTenantContext(null));

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddLaranetMultiTenancy();
        services.AddSingleton<ITenantContext>(new TestTenantContext(null));
        services.AddScoped(_ => database.Context);
        services.AddLaranetMultiTenancyEntityFrameworkCore<TenantTestContext>();
        await using var provider = services.BuildServiceProvider();

        using var scope = provider.CreateScope();
        var catalog = scope.ServiceProvider.GetRequiredService<ITenantService>();

        var tenant = await catalog.CreateAsync("tenant-c", "Tenant C", "c");
        var found = await catalog.GetByIdAsync("tenant-c");

        Assert.NotNull(found);
        Assert.Equal(tenant.Id, found.Id);
        Assert.Equal(3, (await catalog.ListAsync()).Count);
        Assert.True(await catalog.DeleteAsync("tenant-c"));
        Assert.Null(await catalog.GetByIdAsync("tenant-c"));
        Assert.Equal(2, (await catalog.ListAsync()).Count);
    }
}

internal sealed class TestTenantContext(string? tenantId) : ITenantContext
{
    public string? TenantId { get; set; } = tenantId;

    public bool IsResolved => !string.IsNullOrWhiteSpace(TenantId);
}

internal sealed class TenantDocument : ISoftDeletable
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string TenantId { get; set; } = string.Empty;

    public bool IsDeleted { get; set; }

    public DateTimeOffset? DeletedAt { get; set; }
}

internal sealed class CompanyRecord
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string CompanyId { get; set; } = string.Empty;
}

internal sealed class SharedRecord
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;
}

internal sealed class TenantTestContext(
    DbContextOptions<TenantTestContext> options,
    ITenantContextAccessor accessor)
    : DbContext(options), ITenantDbContext
{
    public DbSet<Tenant> Tenants => Set<Tenant>();

    public DbSet<TenantDocument> Documents => Set<TenantDocument>();

    public DbSet<CompanyRecord> CompanyRecords => Set<CompanyRecord>();

    public DbSet<SharedRecord> SharedRecords => Set<SharedRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplySoftDeleteQueryFilters();
        modelBuilder.ApplyLaranetMultiTenancy(accessor);
    }
}

internal sealed class MultiTenancyDatabase(
    TenantTestContext context,
    IDisposable? connection) : IAsyncDisposable
{
    public TenantTestContext Context { get; } = context;

    public async ValueTask DisposeAsync()
    {
        await Context.DisposeAsync();
        connection?.Dispose();
    }
}

internal static class MultiTenancyContextFactory
{
    private const string DefaultSqlServerConnection =
        "Server=localhost,1433;Database=laranet_tests;User Id=sa;Password=Laranet!Tests1;TrustServerCertificate=True;Encrypt=True;Pooling=False";
    private const string DefaultPostgreSqlConnection =
        "Host=localhost;Port=5432;Database=laranet_tests;Username=postgres;Password=laranet;Pooling=false";
    private const string DefaultMySqlConnection =
        "Server=localhost;Port=3306;Database=laranet_tests;User Id=root;Password=laranet;SslMode=Disabled;AllowPublicKeyRetrieval=True;Pooling=False";

    public static async Task<MultiTenancyDatabase> CreateAsync(
        DataTestProvider provider,
        TestTenantContext tenantContext,
        MultiTenancyOptions? options = null)
    {
        var originalTenantId = tenantContext.TenantId;
        var accessor = new TestTenantContextAccessor(tenantContext);
        var interceptor = new TenantSaveChangesInterceptor(
            tenantContext,
            Options.Create(options ?? new MultiTenancyOptions()));
        var (context, connection) = await CreateContextAsync(
            provider,
            accessor,
            interceptor);

        await context.Database.EnsureCreatedAsync();

        // The tenant catalog is shared; scoped rows are seeded under their own tenant.
        context.Tenants.AddRange(
            new Tenant { Id = "tenant-a", Name = "Tenant A", Slug = "a" },
            new Tenant { Id = "tenant-b", Name = "Tenant B", Slug = "b" });
        context.SharedRecords.AddRange(
            new SharedRecord { Name = "Shared 1" },
            new SharedRecord { Name = "Shared 2" });
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();

        tenantContext.TenantId = "tenant-a";
        context.Documents.AddRange(
            new TenantDocument { Name = "A active", TenantId = "tenant-a" },
            new TenantDocument { Name = "A deleted", TenantId = "tenant-a", IsDeleted = true });
        context.CompanyRecords.Add(
            new CompanyRecord { Name = "A company", CompanyId = "tenant-a" });
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();

        tenantContext.TenantId = "tenant-b";
        context.Documents.Add(
            new TenantDocument { Name = "B active", TenantId = "tenant-b" });
        context.CompanyRecords.Add(
            new CompanyRecord { Name = "B company", CompanyId = "tenant-b" });
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();

        tenantContext.TenantId = originalTenantId;

        return new MultiTenancyDatabase(context, connection);
    }

    private static async Task<(TenantTestContext Context, IDisposable? Connection)> CreateContextAsync(
        DataTestProvider provider,
        ITenantContextAccessor accessor,
        TenantSaveChangesInterceptor interceptor)
    {
        switch (provider)
        {
            case DataTestProvider.Sqlite:
                {
                    var connection = new Microsoft.Data.Sqlite.SqliteConnection("Data Source=:memory:");
                    await connection.OpenAsync();
                    var options = new DbContextOptionsBuilder<TenantTestContext>()
                        .UseSqlite(connection)
                        .AddInterceptors(interceptor)
                        .Options;
                    return (new TenantTestContext(options, accessor), connection);
                }

            case DataTestProvider.SqlServer:
                {
                    var builder = new SqlConnectionStringBuilder(
                        Environment.GetEnvironmentVariable("LARANET_SQLSERVER_CONNECTION")
                        ?? DefaultSqlServerConnection)
                    {
                        InitialCatalog = $"LaranetTenancyTests_{Guid.NewGuid():N}",
                        Pooling = false,
                    };
                    var options = new DbContextOptionsBuilder<TenantTestContext>()
                        .UseSqlServer(builder.ConnectionString)
                        .AddInterceptors(interceptor)
                        .Options;
                    return (new TenantTestContext(options, accessor), null);
                }

            case DataTestProvider.PostgreSql:
                {
                    var builder = new NpgsqlConnectionStringBuilder(
                        Environment.GetEnvironmentVariable("LARANET_POSTGRES_CONNECTION")
                        ?? DefaultPostgreSqlConnection)
                    {
                        Database = $"laranet_tenancy_tests_{Guid.NewGuid():N}",
                        Pooling = false,
                    };
                    var options = new DbContextOptionsBuilder<TenantTestContext>()
                        .UseNpgsql(builder.ConnectionString)
                        .AddInterceptors(interceptor)
                        .Options;
                    return (new TenantTestContext(options, accessor), null);
                }

            case DataTestProvider.MySql:
                {
                    var builder = new MySqlConnectionStringBuilder(
                        Environment.GetEnvironmentVariable("LARANET_MYSQL_CONNECTION")
                        ?? DefaultMySqlConnection)
                    {
                        Database = $"laranet_tenancy_tests_{Guid.NewGuid():N}",
                    };
                    var options = new DbContextOptionsBuilder<TenantTestContext>()
                        .UseMySQL(builder.ConnectionString)
                        .AddInterceptors(interceptor)
                        .Options;
                    return (new TenantTestContext(options, accessor), null);
                }

            default:
                throw new NotSupportedException($"Provider '{provider}' is not supported.");
        }
    }

}

internal sealed class TestTenantContextAccessor(ITenantContext context) : ITenantContextAccessor
{
    public string? CurrentTenantId => context.TenantId;
}
