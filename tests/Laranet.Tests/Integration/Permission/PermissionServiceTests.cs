using Laranet.Permission;
using Laranet.Permission.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PermissionEntity = Laranet.Permission.Entities.Permission;

namespace Laranet.Tests.Integration.Permission;

public class PermissionServiceTests
{
    [Fact]
    public async Task CreatePermissionAsync_ShouldPersistAndRejectDuplicates()
    {
        await using var fixture = await Fixture.CreateAsync();

        var permission = await fixture.Permissions.CreatePermissionAsync(
            "students.view", "View students");

        Assert.Equal("students.view", permission.Name);
        Assert.Equal("View students", permission.Description);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => fixture.Permissions.CreatePermissionAsync("students.view"));
    }

    [Fact]
    public async Task AssignToRoleAsync_ShouldGrantPermissionToUsersInRole()
    {
        await using var fixture = await Fixture.CreateAsync();
        await fixture.CreateRoleAsync("Administrator");
        await fixture.CreateUserAsync("user-1", ["Administrator"]);
        await fixture.Permissions.CreatePermissionAsync("students.view");

        await fixture.Permissions.AssignToRoleAsync("Administrator", "students.view");

        Assert.True(await fixture.Permissions.HasPermissionAsync("user-1", "students.view"));
        Assert.False(await fixture.Permissions.HasPermissionAsync("user-1", "students.delete"));
    }

    [Fact]
    public async Task MultipleRoles_ShouldUnionPermissions()
    {
        await using var fixture = await Fixture.CreateAsync();
        await fixture.CreateRoleAsync("Teacher");
        await fixture.CreateRoleAsync("Reviewer");
        await fixture.CreateUserAsync("user-1", ["Teacher", "Reviewer"]);
        await fixture.Permissions.CreatePermissionAsync("students.view");
        await fixture.Permissions.CreatePermissionAsync("students.review");

        await fixture.Permissions.AssignToRoleAsync("Teacher", "students.view");
        await fixture.Permissions.AssignToRoleAsync("Reviewer", "students.review");

        var effective = await fixture.Permissions.GetEffectivePermissionsAsync("user-1");

        Assert.Equal(["students.review", "students.view"], effective);
    }

    [Fact]
    public async Task DirectGrant_ShouldApplyWithoutRoles()
    {
        await using var fixture = await Fixture.CreateAsync();
        await fixture.CreateUserAsync("user-1");
        await fixture.Permissions.CreatePermissionAsync("students.delete");

        await fixture.Permissions.AssignToUserAsync("user-1", "students.delete");

        Assert.True(await fixture.Permissions.HasPermissionAsync("user-1", "students.delete"));
    }

    [Fact]
    public async Task DirectDenial_ShouldOverrideRoleAndDirectGrants()
    {
        await using var fixture = await Fixture.CreateAsync();
        await fixture.CreateRoleAsync("Administrator");
        await fixture.CreateUserAsync("user-1", ["Administrator"]);
        await fixture.Permissions.CreatePermissionAsync("students.delete");
        await fixture.Permissions.CreatePermissionAsync("students.view");

        await fixture.Permissions.AssignToRoleAsync("Administrator", "students.delete");
        await fixture.Permissions.AssignToRoleAsync("Administrator", "students.view");
        await fixture.Permissions.DenyToUserAsync("user-1", "students.delete");

        var effective = await fixture.Permissions.GetEffectivePermissionsAsync("user-1");

        Assert.Equal(["students.view"], effective);
        Assert.False(await fixture.Permissions.HasPermissionAsync("user-1", "students.delete"));
    }

    [Fact]
    public async Task Cache_ShouldInvalidateOnMutations()
    {
        await using var fixture = await Fixture.CreateAsync();
        await fixture.CreateUserAsync("user-1");
        await fixture.Permissions.CreatePermissionAsync("students.view");

        Assert.False(await fixture.Permissions.HasPermissionAsync("user-1", "students.view"));

        await fixture.Permissions.AssignToUserAsync("user-1", "students.view");
        Assert.True(await fixture.Permissions.HasPermissionAsync("user-1", "students.view"));

        await fixture.Permissions.RevokeFromUserAsync("user-1", "students.view");
        Assert.False(await fixture.Permissions.HasPermissionAsync("user-1", "students.view"));
    }

    [Fact]
    public async Task DeletePermissionAsync_ShouldRemoveAssignments()
    {
        await using var fixture = await Fixture.CreateAsync();
        await fixture.CreateRoleAsync("Administrator");
        await fixture.CreateUserAsync("user-1", ["Administrator"]);
        await fixture.Permissions.CreatePermissionAsync("students.view");
        await fixture.Permissions.AssignToRoleAsync("Administrator", "students.view");
        await fixture.Permissions.AssignToUserAsync("user-1", "students.view");

        await fixture.Permissions.DeletePermissionAsync("students.view");

        Assert.Empty(await fixture.Db.RolePermissions.ToArrayAsync());
        Assert.Empty(await fixture.Db.UserPermissions.ToArrayAsync());
        Assert.False(await fixture.Permissions.HasPermissionAsync("user-1", "students.view"));
    }

    [Fact]
    public async Task AssignToRoleAsync_ShouldFail_WhenRoleOrPermissionIsMissing()
    {
        await using var fixture = await Fixture.CreateAsync();
        await fixture.CreateRoleAsync("Administrator");
        await fixture.Permissions.CreatePermissionAsync("students.view");

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => fixture.Permissions.AssignToRoleAsync("Missing", "students.view"));
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => fixture.Permissions.AssignToRoleAsync("Administrator", "missing.permission"));
    }

    private sealed class Fixture : IAsyncDisposable
    {
        private readonly ServiceProvider provider;
        private readonly IServiceScope scope;

        private Fixture(ServiceProvider provider, IServiceScope scope)
        {
            this.provider = provider;
            this.scope = scope;
            Db = scope.ServiceProvider.GetRequiredService<TestPermissionDbContext>();
            Permissions = scope.ServiceProvider.GetRequiredService<IPermissionService>();
        }

        public TestPermissionDbContext Db { get; }
        public IPermissionService Permissions { get; }

        public static async Task<Fixture> CreateAsync()
        {
            var connection = new SqliteConnection("DataSource=:memory:");
            await connection.OpenAsync();

            var services = new ServiceCollection();
            services.AddLogging();
            services.AddDbContext<TestPermissionDbContext>(options => options.UseSqlite(connection));
            services.AddIdentityCore<IdentityUser>()
                .AddRoles<IdentityRole>()
                .AddEntityFrameworkStores<TestPermissionDbContext>();
            services.AddMemoryCache();
            services.AddLaranetPermissions<TestPermissionDbContext>();

            var provider = services.BuildServiceProvider();
            var scope = provider.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<TestPermissionDbContext>();
            await db.Database.EnsureCreatedAsync();

            return new Fixture(provider, scope);
        }

        public async Task CreateRoleAsync(string name)
        {
            var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            var result = await roles.CreateAsync(new IdentityRole(name));

            Assert.True(result.Succeeded);
        }

        public async Task CreateUserAsync(string id, string[]? roleNames = null)
        {
            var userName = id;
            Db.Users.Add(new IdentityUser { Id = id, UserName = userName, Email = $"{userName}@example.com" });

            foreach (var roleName in roleNames ?? [])
            {
                var role = await Db.Roles.SingleAsync(role => role.Name == roleName);
                Db.UserRoles.Add(new IdentityUserRole<string> { UserId = id, RoleId = role.Id });
            }

            await Db.SaveChangesAsync();
        }

        public async ValueTask DisposeAsync()
        {
            scope.Dispose();
            await provider.DisposeAsync();
        }
    }

    private sealed class TestPermissionDbContext(DbContextOptions<TestPermissionDbContext> options)
        : IdentityDbContext<IdentityUser, IdentityRole, string>(options), IPermissionDbContext
    {
        public DbSet<PermissionEntity> Permissions => Set<PermissionEntity>();
        public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
        public DbSet<UserPermission> UserPermissions => Set<UserPermission>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.ApplyLaranetPermissions();
        }
    }
}
