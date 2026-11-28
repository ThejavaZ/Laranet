using Laranet.Admin;
using Laranet.Admin.EntityFrameworkCore;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Laranet.Tests.Integration.Admin;

public class EfCoreAdminDataAdapterTests
{
    [Fact]
    public async Task Adapter_ShouldSearchFilterOrderAndPaginateWithSqlite()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = CreateDb(connection);
        db.Products.AddRange(
            new AdminProduct { Name = "Keyboard", Price = 99m, IsActive = true },
            new AdminProduct { Name = "Monitor", Price = 249m, IsActive = true },
            new AdminProduct { Name = "Mouse", Price = 39m, IsActive = false });
        await db.SaveChangesAsync();
        var adapter = new EfCoreAdminDataAdapter(db);

        var page = await adapter.ListAsync(
            Resource,
            new AdminQuery(
                Page: 1,
                PageSize: 1,
                Search: "o",
                Filters: new Dictionary<string, string?> { ["IsActive"] = "true" },
                SortBy: "Price",
                SortDescending: true));

        Assert.Equal(2, page.TotalCount);
        Assert.Single(page.Items);
        Assert.Equal("Monitor", page.Items[0]["Name"]);
    }

    [Fact]
    public async Task Adapter_ShouldCreateUpdateAndSoftDelete()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = CreateDb(connection);
        var adapter = new EfCoreAdminDataAdapter(db);

        var created = await adapter.CreateAsync(
            Resource,
            new Dictionary<string, object?>
            {
                ["Name"] = "Keyboard",
                ["Price"] = "99",
                ["IsActive"] = "true",
            });
        var id = Convert.ToInt32(created["Id"]);

        await adapter.UpdateAsync(
            Resource,
            id,
            new Dictionary<string, object?> { ["Name"] = "Mechanical Keyboard" });
        await adapter.DeleteAsync(Resource, id);

        var entity = await db.Products.SingleAsync();

        Assert.Equal("Mechanical Keyboard", entity.Name);
        Assert.True(entity.IsDeleted);
        Assert.NotNull(entity.DeletedAt);
    }

    [Fact]
    public async Task Adapter_ShouldApplyValuesFromFields_WhenFormIsNotDefined()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = CreateDb(connection);
        var adapter = new EfCoreAdminDataAdapter(db);

        await adapter.CreateAsync(
            ResourceWithoutForm,
            new Dictionary<string, object?>
            {
                ["Id"] = "",
                ["Name"] = "Keyboard",
                ["Price"] = "99",
                ["IsActive"] = "true",
            });

        var entity = await db.Products.SingleAsync();

        Assert.Equal("Keyboard", entity.Name);
        Assert.Equal(99m, entity.Price);
        Assert.True(entity.IsActive);
        Assert.False(entity.IsDeleted);
    }

    private static AdminDbContext CreateDb(SqliteConnection connection)
    {
        var options = new DbContextOptionsBuilder<AdminDbContext>()
            .UseSqlite(connection)
            .Options;
        var db = new AdminDbContext(options);
        db.Database.EnsureCreated();

        return db;
    }

    [Fact]
    public async Task Adapter_ShouldRejectDelete_WhenNonCascadingRelationStillReferencesRow()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = CreateDb(connection);
        var category = new AdminCategory { Name = "Keyboards" };
        db.Categories.Add(category);
        await db.SaveChangesAsync();
        db.CategoryItems.Add(new AdminCategoryItem { CategoryId = category.Id });
        await db.SaveChangesAsync();

        var adapter = new EfCoreAdminDataAdapter(db);

        var error = await Assert.ThrowsAsync<InvalidOperationException>(
            () => adapter.DeleteAsync(CategoryResource, category.Id));

        Assert.Contains("CategoryItem", error.Message, StringComparison.Ordinal);
        Assert.Contains("CategoryId", error.Message, StringComparison.Ordinal);
        Assert.NotNull(await db.Categories.SingleAsync());

        db.CategoryItems.Remove(await db.CategoryItems.SingleAsync());
        await db.SaveChangesAsync();

        await adapter.DeleteAsync(CategoryResource, category.Id);

        Assert.Empty(await db.Categories.ToListAsync());
    }

    [Fact]
    public async Task Adapter_ShouldAllowDelete_WhenOnlyCascadingRelationsReferenceRow()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = CreateDb(connection);
        var parent = new AdminGroup { Name = "Admins" };
        db.Groups.Add(parent);
        await db.SaveChangesAsync();
        db.GroupItems.Add(new AdminGroupItem { GroupId = parent.Id });
        await db.SaveChangesAsync();

        var adapter = new EfCoreAdminDataAdapter(db);
        await adapter.DeleteAsync(GroupResource, parent.Id);

        Assert.Empty(await db.Groups.ToListAsync());
        Assert.Empty(await db.GroupItems.ToListAsync());
    }

    [Fact]
    public async Task Adapter_ShouldNotBlockSoftDelete_WhenRelationsStillReferenceRow()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = CreateDb(connection);
        var adapter = new EfCoreAdminDataAdapter(db);

        var created = await adapter.CreateAsync(
            Resource,
            new Dictionary<string, object?>
            {
                ["Name"] = "Keyboard",
                ["Price"] = "99",
                ["IsActive"] = "true",
            });

        await adapter.DeleteAsync(Resource, created["Id"]!);

        Assert.True((await db.Products.SingleAsync()).IsDeleted);
    }

    private static AdminResource Resource { get; } = new(
        "Products",
        typeof(AdminProduct),
        [
            new AdminField("Id", "ID", typeof(int), IsKey: true, IsReadOnly: true),
            new AdminField("Name", "Name", typeof(string), IsSearchable: true, IsOrderable: true),
            new AdminField("Price", "Price", typeof(decimal), IsOrderable: true),
            new AdminField("IsActive", "Active", typeof(bool), IsFilterable: true),
            new AdminField("IsDeleted", "Deleted", typeof(bool), IsReadOnly: true),
            new AdminField("DeletedAt", "Deleted at", typeof(DateTimeOffset?), IsReadOnly: true),
        ],
        [new AdminFilter("IsActive", "Active", typeof(bool))],
        [],
        Form: new AdminForm(
        [
            new AdminField("Name", "Name", typeof(string)),
            new AdminField("Price", "Price", typeof(decimal)),
            new AdminField("IsActive", "Active", typeof(bool)),
        ]));

    private static AdminResource ResourceWithoutForm { get; } = new(
        "Products",
        typeof(AdminProduct),
        [
            new AdminField("Id", "ID", typeof(int), IsKey: true, IsReadOnly: true),
            new AdminField("Name", "Name", typeof(string)),
            new AdminField("Price", "Price", typeof(decimal)),
            new AdminField("IsActive", "Active", typeof(bool)),
            new AdminField("IsDeleted", "Deleted", typeof(bool), IsReadOnly: true),
            new AdminField("DeletedAt", "Deleted at", typeof(DateTimeOffset?), IsReadOnly: true),
        ],
        [],
        []);

    private static AdminResource CategoryResource { get; } = new(
        "Categories",
        typeof(AdminCategory),
        [
            new AdminField("Id", "ID", typeof(int), IsKey: true, IsReadOnly: true),
            new AdminField("Name", "Name", typeof(string)),
        ],
        [],
        []);

    private static AdminResource GroupResource { get; } = new(
        "Groups",
        typeof(AdminGroup),
        [
            new AdminField("Id", "ID", typeof(int), IsKey: true, IsReadOnly: true),
            new AdminField("Name", "Name", typeof(string)),
        ],
        [],
        []);

    private sealed class AdminProduct
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public decimal Price { get; set; }

        public bool IsActive { get; set; }

        public bool IsDeleted { get; set; }

        public DateTimeOffset? DeletedAt { get; set; }
    }

    private sealed class AdminCategory
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;
    }

    private sealed class AdminCategoryItem
    {
        public int Id { get; set; }

        public int CategoryId { get; set; }

        public AdminCategory? Category { get; set; }
    }

    private sealed class AdminGroup
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;
    }

    private sealed class AdminGroupItem
    {
        public int Id { get; set; }

        public int GroupId { get; set; }

        public AdminGroup? Group { get; set; }
    }

    private sealed class AdminDbContext(DbContextOptions<AdminDbContext> options)
        : DbContext(options)
    {
        public DbSet<AdminProduct> Products => Set<AdminProduct>();

        public DbSet<AdminCategory> Categories => Set<AdminCategory>();

        public DbSet<AdminCategoryItem> CategoryItems => Set<AdminCategoryItem>();

        public DbSet<AdminGroup> Groups => Set<AdminGroup>();

        public DbSet<AdminGroupItem> GroupItems => Set<AdminGroupItem>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<AdminCategoryItem>()
                .HasOne(item => item.Category)
                .WithMany()
                .HasForeignKey(item => item.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<AdminGroupItem>()
                .HasOne(item => item.Group)
                .WithMany()
                .HasForeignKey(item => item.GroupId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
