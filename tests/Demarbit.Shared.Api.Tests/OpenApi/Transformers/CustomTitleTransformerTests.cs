using Demarbit.Shared.Api.OpenApi.Transformers;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi;
using MSOptions = Microsoft.Extensions.Options;

namespace Demarbit.Shared.Api.Tests.OpenApi.Transformers;

public class CustomTitleTransformerTests
{
    private static CustomTitleTransformer CreateTransformer(string applicationName = "My API")
    {
        var options = MSOptions.Options.Create(new Demarbit.Shared.Api.Options.OpenApiOptions
        {
            ApplicationName = applicationName
        });
        return new CustomTitleTransformer(options);
    }

    private static OpenApiDocumentTransformerContext CreateContext(string documentName)
    {
        return new OpenApiDocumentTransformerContext
        {
            DocumentName = documentName,
            DescriptionGroups = [],
            ApplicationServices = new ServiceCollection().BuildServiceProvider()
        };
    }

    [Fact]
    public async Task TransformAsync_SinglePartName_FormatsAsTitleCase()
    {
        var transformer = CreateTransformer("My API");
        var document = new OpenApiDocument();
        var context = CreateContext("clients");

        await transformer.TransformAsync(document, context, CancellationToken.None);

        Assert.Equal("My API | Clients", document.Info.Title);
    }

    [Fact]
    public async Task TransformAsync_TwoPartName_FormatsWithParentheses()
    {
        var transformer = CreateTransformer("My API");
        var document = new OpenApiDocument();
        var context = CreateContext("clients.management");

        await transformer.TransformAsync(document, context, CancellationToken.None);

        Assert.Equal("My API | Management (Clients)", document.Info.Title);
    }

    [Fact]
    public async Task TransformAsync_ThreePartName_JoinsSecondaryParts()
    {
        var transformer = CreateTransformer("My API");
        var document = new OpenApiDocument();
        var context = CreateContext("clients.management.advanced");

        await transformer.TransformAsync(document, context, CancellationToken.None);

        Assert.Equal("My API | Management Advanced (Clients)", document.Info.Title);
    }

    [Fact]
    public async Task TransformAsync_UsesApplicationNameFromOptions()
    {
        var transformer = CreateTransformer("Custom App");
        var document = new OpenApiDocument();
        var context = CreateContext("users");

        await transformer.TransformAsync(document, context, CancellationToken.None);

        Assert.Equal("Custom App | Users", document.Info.Title);
    }

    [Fact]
    public async Task TransformAsync_UppercasesFirstLetter()
    {
        var transformer = CreateTransformer("API");
        var document = new OpenApiDocument();
        var context = CreateContext("lowercase");

        await transformer.TransformAsync(document, context, CancellationToken.None);

        Assert.Equal("API | Lowercase", document.Info.Title);
    }

    [Fact]
    public async Task TransformAsync_ReturnsCompletedTask()
    {
        var transformer = CreateTransformer();
        var document = new OpenApiDocument();
        var context = CreateContext("test");

        var task = transformer.TransformAsync(document, context, CancellationToken.None);

        Assert.True(task.IsCompleted);
    }
}
