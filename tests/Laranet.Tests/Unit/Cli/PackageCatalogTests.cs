using Laranet.Cli;
using Laranet.Cli.Generation;

namespace Laranet.Tests.Unit.Cli;

public class PackageCatalogTests
{
    [Fact]
    public void Parse_ShouldResolveAliasesAndIdentifiers()
    {
        var packages = PackageCatalog.Parse(
            ["data", "Laranet.EntityFrameworkCore", "validation"]);

        Assert.Equal(
            [
                "Laranet.Data",
                "Laranet.EntityFrameworkCore",
                "Laranet.AspNetCore.Validation",
            ],
            packages);
    }

    [Fact]
    public void Parse_ShouldAcceptCommaSeparatedAndRepeatedValuesAndDeduplicate()
    {
        var packages = PackageCatalog.Parse(["data,efcore", "data"]);

        Assert.Equal(["Laranet.Data", "Laranet.EntityFrameworkCore"], packages);
    }

    [Fact]
    public void Parse_ShouldReturnEmpty_WhenNothingIsSelected()
    {
        Assert.Empty(PackageCatalog.Parse(null));
        Assert.Empty(PackageCatalog.Parse([]));
        Assert.Empty(PackageCatalog.Parse([""]));
    }

    [Fact]
    public void Parse_ShouldResolveEveryPublishedName()
    {
        foreach (var name in PackageCatalog.Names)
        {
            var packages = PackageCatalog.Parse([name]);

            Assert.Single(packages);
            Assert.StartsWith("Laranet.", packages[0], StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Parse_ShouldRejectUnknownPackage()
    {
        var exception = Assert.Throws<CliException>(
            () => PackageCatalog.Parse(["blazor"]));

        Assert.Contains("not a known package", exception.Message, StringComparison.Ordinal);
        Assert.Contains("data", exception.Message, StringComparison.Ordinal);
    }
}
