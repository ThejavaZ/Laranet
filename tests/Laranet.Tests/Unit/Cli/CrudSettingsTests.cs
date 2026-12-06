using Laranet.Cli;
using Laranet.Cli.Generation;
using Laranet.Tests.TestSupport;

namespace Laranet.Tests.Unit.Cli;

public class CrudSettingsTests
{
    [Fact]
    public void Load_ShouldReturnDefaults_WhenFileIsMissing()
    {
        using var directory = new TemporaryDirectory();

        var settings = CrudSettings.Load(directory.Root);

        Assert.Equal("Id", settings.EffectiveKey);
        Assert.Equal("IsDeleted", settings.EffectiveSoftDelete);
        Assert.Equal("DeletedAt", settings.EffectiveDeletedAt);
        Assert.False(settings.DeclaresSoftDelete);
        Assert.Empty(settings.ServerManagedProperties);
    }

    [Fact]
    public void Load_ShouldReadConfiguredNames()
    {
        using var directory = new TemporaryDirectory();
        WriteSettings(
            directory,
            """
            {
              "keyProperty": "BrandId",
              "serverManagedProperties": ["CreatedOn", "ModifiedOn"],
              "softDeleteProperty": "Deleted",
              "deletedAtProperty": "DeletedOn"
            }
            """);

        var settings = CrudSettings.Load(directory.Root);

        Assert.Equal("BrandId", settings.EffectiveKey);
        Assert.Equal("Deleted", settings.EffectiveSoftDelete);
        Assert.Equal("DeletedOn", settings.EffectiveDeletedAt);
        Assert.True(settings.DeclaresSoftDelete);
        Assert.Equal(2, settings.ServerManagedProperties.Count);
    }

    [Fact]
    public void Load_ShouldWalkUpFromOutputDirectory()
    {
        using var directory = new TemporaryDirectory();
        WriteSettings(directory, """{ "keyProperty": "ProductId" }""");
        var nested = directory.GetPath("src", "App", "Models");
        Directory.CreateDirectory(nested);

        var settings = CrudSettings.Load(nested);

        Assert.Equal("ProductId", settings.EffectiveKey);
    }

    [Fact]
    public void Load_ShouldRejectUnknownSetting()
    {
        using var directory = new TemporaryDirectory();
        WriteSettings(directory, """{ "keyPropery": "BrandId" }""");

        var exception = Assert.Throws<CliException>(
            () => CrudSettings.Load(directory.Root));

        Assert.Contains("keyPropery", exception.Message, StringComparison.Ordinal);
        Assert.Contains("keyProperty", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Load_ShouldRejectInvalidJson()
    {
        using var directory = new TemporaryDirectory();
        WriteSettings(directory, "{ not json");

        var exception = Assert.Throws<CliException>(
            () => CrudSettings.Load(directory.Root));

        Assert.Contains("not valid JSON", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Load_ShouldRejectNonObjectDocument()
    {
        using var directory = new TemporaryDirectory();
        WriteSettings(directory, """["keyProperty"]""");

        Assert.Throws<CliException>(() => CrudSettings.Load(directory.Root));
    }

    [Fact]
    public void IsServerManaged_ShouldCoverConfiguredNames()
    {
        var settings = new CrudSettings(
            "BrandId",
            ["CreatedOn"],
            "Deleted",
            "DeletedOn");

        Assert.True(settings.IsServerManaged("BrandId"));
        Assert.True(settings.IsServerManaged("CreatedOn"));
        Assert.True(settings.IsServerManaged("Deleted"));
        Assert.True(settings.IsServerManaged("DeletedOn"));
        Assert.False(settings.IsServerManaged("Name"));
        Assert.True(settings.IsSoftDeleteState("DeletedOn"));
    }

    [Fact]
    public void IsServerManaged_ShouldKeepBuiltInNames_WhenNothingIsConfigured()
    {
        var settings = CrudSettings.Default;

        Assert.True(settings.IsServerManaged("Id"));
        Assert.True(settings.IsServerManaged("CreatedAt"));
        Assert.True(settings.IsServerManaged("UpdatedAt"));
        Assert.True(settings.IsServerManaged("IsDeleted"));
        Assert.True(settings.IsServerManaged("DeletedAt"));
        Assert.False(settings.IsServerManaged("Name"));
    }

    [Fact]
    public void IsServerManaged_ShouldKeepBuiltInNames_WhenFileOmitsThem()
    {
        var settings = new CrudSettings("BrandId", [], null, null);

        Assert.True(settings.IsServerManaged("BrandId"));
        Assert.True(settings.IsServerManaged("CreatedAt"));
        Assert.True(settings.IsServerManaged("UpdatedAt"));
        Assert.False(settings.IsServerManaged("CreatedOn"));
    }

    private static void WriteSettings(TemporaryDirectory directory, string content)
    {
        var path = directory.GetPath(".laranet", "crud.json");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content);
    }
}
