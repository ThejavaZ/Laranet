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
    public void Parse_ShouldResolveEveryPublishedNameAndIdentifier()
    {
        foreach (var name in PackageCatalog.Names)
        {
            var packages = PackageCatalog.Parse([name]);

            Assert.Single(packages);
            Assert.True(
                packages[0] == "Laranet" ||
                packages[0].StartsWith("Laranet.", StringComparison.Ordinal));
        }

        foreach (var id in PackageCatalog.All)
        {
            Assert.Equal([id], PackageCatalog.Parse([id]));
        }

        Assert.Equal(PackageCatalog.All.Count, PackageCatalog.Names.Count);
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
