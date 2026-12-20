using Laranet.Cli;
using Laranet.Cli.Generation;

namespace Laranet.Tests.Unit.Cli;

public class DatabaseProviderCatalogTests
{
    [Fact]
    public void Parse_ShouldDefaultToSqlite()
    {
        Assert.Equal(DatabaseProvider.Sqlite, DatabaseProviderCatalog.Parse(null));
        Assert.Equal(DatabaseProvider.Sqlite, DatabaseProviderCatalog.Parse("   "));
    }

    [Theory]
    [InlineData("sqlite", "Sqlite")]
    [InlineData("sqlserver", "SqlServer")]
    [InlineData("mssql", "SqlServer")]
    [InlineData("postgres", "Postgres")]
    [InlineData("postgresql", "Postgres")]
    [InlineData("psql", "Postgres")]
    [InlineData("mysql", "MySql")]
    [InlineData("mariadb", "MariaDb")]
    [InlineData("maria", "MariaDb")]
    public void Parse_ShouldAcceptNamesAndAliases(string value, string expected)
    {
        Assert.Equal(
            Enum.Parse<DatabaseProvider>(expected),
            DatabaseProviderCatalog.Parse(value));
    }

    [Fact]
    public void Parse_ShouldRejectUnknownProvider()
    {
        var exception = Assert.Throws<CliException>(
            () => DatabaseProviderCatalog.Parse("oracle"));

        Assert.Contains("not a known database provider", exception.Message);
        Assert.Contains("sqlite", exception.Message);
        Assert.Contains("mariadb", exception.Message);
    }

    [Fact]
    public void Resolve_ShouldDescribeEveryProvider()
    {
        var providers = Enum.GetValues<DatabaseProvider>();

        Assert.Equal(providers.Length, DatabaseProviderCatalog.Names.Count);

        foreach (var provider in providers)
        {
            var definition = DatabaseProviderCatalog.Resolve(provider);

            Assert.Equal(provider, definition.Provider);
            Assert.Contains("EntityFrameworkCore", definition.PackageId, StringComparison.Ordinal);
            Assert.True(definition.PackageVersion.Length > 0);
        }
    }

    [Fact]
    public void DefaultConnectionString_ShouldPointSqliteToDatabaseFolder()
    {
        Assert.Equal(
            "Data Source=Database/shop-api.db",
            DatabaseProviderCatalog.DefaultConnectionString(DatabaseProvider.Sqlite, "shop-api"));
        Assert.Equal(
            string.Empty,
            DatabaseProviderCatalog.DefaultConnectionString(DatabaseProvider.SqlServer, "shop-api"));
    }

    [Fact]
    public void ConnectionExample_ShouldUseTheProjectName()
    {
        foreach (var provider in Enum.GetValues<DatabaseProvider>())
        {
            Assert.Contains(
                "shop-api",
                DatabaseProviderCatalog.ConnectionExample(provider, "shop-api"),
                StringComparison.Ordinal);
        }
    }
}
