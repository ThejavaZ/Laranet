using Laranet.Cli.Generation;

namespace Laranet.Tests.Unit.Cli;

public class TemplateResourcesTests
{
    [Theory]
    [InlineData("EntityTemplate", "{{Namespace}}")]
    [InlineData("RequestTemplate", "{{Entity}}")]
    [InlineData("ResponseTemplate", "{{Parameters}}")]
    [InlineData("SimpleControllerTemplate", "{{Context}}")]
    [InlineData("ServiceTemplate", "{{Service}}")]
    [InlineData("ServiceControllerTemplate", "{{Controller}}")]
    [InlineData("RepositoryInterfaceTemplate", "{{Entity}}")]
    [InlineData("RepositoryTemplate", "{{Context}}")]
    [InlineData("CleanServiceTemplate", "{{Service}}")]
    [InlineData("RegistrationTemplate", "{{Registrations}}")]
    public void Crud_ShouldLoadEmbeddedTemplate(string name, string placeholder)
    {
        var content = TemplateResources.Crud(name);

        Assert.Contains(placeholder, content, StringComparison.Ordinal);
        Assert.DoesNotContain("\r", content, StringComparison.Ordinal);
    }

    [Fact]
    public void Crud_ShouldThrow_WhenTemplateIsNotEmbedded()
    {
        var exception = Assert.Throws<InvalidOperationException>(
            () => TemplateResources.Crud("DoesNotExist"));

        Assert.Contains("DoesNotExist", exception.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("page", "@page")]
    [InlineData("view", "{{ViewName}}")]
    [InlineData("request", "{{Properties}}")]
    [InlineData("requestvalidator", "{{Rules}}")]
    [InlineData("enum", "{{Name}}")]
    [InlineData("mail", "{{Name}}")]
    [InlineData("mailview", "@model")]
    [InlineData("component", "{{Name}}")]
    public void Generator_ShouldLoadEmbeddedTemplate(string name, string token)
    {
        var content = TemplateResources.Generator(name);

        Assert.Contains(token, content, StringComparison.Ordinal);
        Assert.DoesNotContain("\r", content, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("sqlite")]
    [InlineData("sqlserver")]
    [InlineData("postgres")]
    [InlineData("mysql")]
    public void Laranet_ShouldLoadMigrationTemplates(string variant)
    {
        foreach (var name in new[]
        {
            "InitialCreate",
            "InitialCreate.Designer",
            "AppDbContextModelSnapshot",
        })
        {
            var content = TemplateResources.Laranet(
                $"Database/Migrations/{variant}/{name}");

            Assert.Contains("{{RootNamespace}}", content, StringComparison.Ordinal);
            Assert.DoesNotContain("\r", content, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Laranet_ShouldLoadWebTemplates()
    {
        Assert.Contains(
            "{{LaranetVersion}}",
            TemplateResources.Laranet("Views/Home/Welcome.cshtml"),
            StringComparison.Ordinal);
        Assert.Contains(
            "StatusCode",
            TemplateResources.Laranet("Views/Home/Error.cshtml"),
            StringComparison.Ordinal);
        Assert.Contains(
            "MapControllerRoute",
            TemplateResources.Laranet("Routes/Web"),
            StringComparison.Ordinal);
        Assert.Contains(
            "MapControllers",
            TemplateResources.Laranet("Routes/Api"),
            StringComparison.Ordinal);
    }

    [Fact]
    public void Laranet_ShouldLoadProviderTemplates()
    {
        Assert.Contains(
            "{{SoftDeleteFilter}}",
            TemplateResources.Laranet("Database/Configurations/UserConfiguration"),
            StringComparison.Ordinal);
        Assert.Contains(
            "ActiveEmail",
            TemplateResources.Laranet("Database/Configurations/UserConfigurationComputed"),
            StringComparison.Ordinal);
        Assert.Contains(
            "GET_LOCK",
            TemplateResources.Laranet("Database/MariaDbHistoryRepository"),
            StringComparison.Ordinal);
        Assert.Contains(
            "ActiveEmail",
            TemplateResources.Laranet("Database/UserActiveColumnsInterceptor"),
            StringComparison.Ordinal);
    }
}
