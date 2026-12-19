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
}
