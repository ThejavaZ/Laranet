using Laranet.Permission;
using Laranet.Permission.Authorization;
using Laranet.Permission.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.AspNetCore.Routing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using PermissionEntity = Laranet.Permission.Entities.Permission;

namespace Laranet.Tests.Integration.Permission;

public class PermissionInspectionTests
{
    [Fact]
    public async Task GetSnapshotAsync_ShouldReturnIdentityDataWithMaskedTokens()
    {
        await using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<InspectionDbContext>()
            .UseSqlite(connection)
            .Options;

        await using var db = new InspectionDbContext(options);
        await db.Database.EnsureCreatedAsync();

        db.Roles.Add(new IdentityRole("Administrator"));
        db.Users.Add(new IdentityUser("admin@example.com"));
        await db.SaveChangesAsync();

        var role = await db.Roles.SingleAsync();
        var user = await db.Users.SingleAsync();
        var permission = new PermissionEntity { Name = "students.view" };
        db.Permissions.Add(permission);
        await db.SaveChangesAsync();

        db.UserRoles.Add(new IdentityUserRole<string> { UserId = user.Id, RoleId = role.Id });
        db.UserClaims.Add(new IdentityUserClaim<string>
        {
            UserId = user.Id,
            ClaimType = "department",
            ClaimValue = "IT",
        });
        db.UserLogins.Add(new IdentityUserLogin<string>
        {
            UserId = user.Id,
            LoginProvider = "Google",
            ProviderKey = "google-123",
        });
        db.UserTokens.Add(new IdentityUserToken<string>
        {
            UserId = user.Id,
            LoginProvider = "Google",
            Name = "access_token",
            Value = "super-secret-token",
        });
        db.RolePermissions.Add(new RolePermission { RoleId = role.Id, PermissionId = permission.Id });
        db.UserPermissions.Add(new UserPermission
        {
            UserId = user.Id,
            PermissionId = permission.Id,
            IsDenied = true,
        });
        await db.SaveChangesAsync();

        var snapshot = await new EfCorePermissionInspectionService<InspectionDbContext>(db)
            .GetSnapshotAsync();

        Assert.Contains(snapshot.Roles, r => r.Name == "Administrator");
        Assert.Contains(snapshot.Permissions, p => p.Name == "students.view");
        Assert.Single(snapshot.UserRoles);
        Assert.Single(snapshot.UserClaims);
        Assert.Single(snapshot.UserLogins);
        Assert.Contains(snapshot.RolePermissions, rp => rp.PermissionName == "students.view");
        Assert.Contains(snapshot.UserPermissions, up => up.IsDenied);
        Assert.All(snapshot.UserTokens, token => Assert.Equal("***", token.Value));
        Assert.DoesNotContain("super-secret-token", snapshot.UserTokens.Select(t => t.Value));
    }

    [Fact]
    public void MapLaranetPermissionEndpoints_ShouldRequireAuthorization()
    {
        var builder = WebApplication.CreateBuilder();
        var app = builder.Build();

        app.MapLaranetPermissionEndpoints();

        var endpoints = ((IEndpointRouteBuilder)app).DataSources
            .SelectMany(source => source.Endpoints)
            .ToArray();

        Assert.NotEmpty(endpoints);
        Assert.All(endpoints, endpoint =>
            Assert.NotNull(endpoint.Metadata.GetMetadata<IAuthorizeData>()));
        Assert.Contains(endpoints, endpoint =>
            endpoint is RouteEndpoint route &&
            route.RoutePattern.RawText == "/api/audit/identity");
    }

    private sealed class InspectionDbContext(DbContextOptions<InspectionDbContext> options)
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
