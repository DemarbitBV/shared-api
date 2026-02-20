using System.Net.Http;
using Demarbit.Shared.Api.OpenApi.Transformers;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi;

namespace Demarbit.Shared.Api.Tests.OpenApi.Transformers;

public class RemoveUnnecessaryContentTypesTransformerTests
{
    private readonly RemoveUnnecessaryContentTypesTransformer _sut = new();

    private static OpenApiDocumentTransformerContext CreateContext()
    {
        return new OpenApiDocumentTransformerContext
        {
            DocumentName = "test",
            DescriptionGroups = [],
            ApplicationServices = new ServiceCollection().BuildServiceProvider()
        };
    }

    private static OpenApiPathItem CreatePathItem(HttpMethod method, OpenApiOperation operation)
    {
        var pathItem = new OpenApiPathItem
        {
            Operations = new Dictionary<HttpMethod, OpenApiOperation>
            {
                [method] = operation
            }
        };
        return pathItem;
    }

    [Fact]
    public async Task TransformAsync_RemovesNonJsonContentTypesFromResponses()
    {
        var responses = new OpenApiResponses();
        responses["200"] = new OpenApiResponse
        {
            Content = new Dictionary<string, OpenApiMediaType>
            {
                ["application/json"] = new OpenApiMediaType(),
                ["text/plain"] = new OpenApiMediaType(),
                ["application/*+json"] = new OpenApiMediaType()
            }
        };
        var operation = new OpenApiOperation { Responses = responses };
        var document = new OpenApiDocument();
        document.Paths["/api/test"] = CreatePathItem(HttpMethod.Get, operation);

        await _sut.TransformAsync(document, CreateContext(), CancellationToken.None);

        var response = (OpenApiResponse)operation.Responses["200"];
        Assert.Single(response.Content!);
        Assert.True(response.Content!.ContainsKey("application/json"));
    }

    [Fact]
    public async Task TransformAsync_RemovesNonJsonContentTypesFromRequestBody()
    {
        var operation = new OpenApiOperation
        {
            RequestBody = new OpenApiRequestBody
            {
                Content = new Dictionary<string, OpenApiMediaType>
                {
                    ["application/json"] = new OpenApiMediaType(),
                    ["text/plain"] = new OpenApiMediaType()
                }
            }
        };
        var document = new OpenApiDocument();
        document.Paths["/api/test"] = CreatePathItem(HttpMethod.Post, operation);

        await _sut.TransformAsync(document, CreateContext(), CancellationToken.None);

        var body = (OpenApiRequestBody)operation.RequestBody!;
        Assert.Single(body.Content!);
        Assert.True(body.Content!.ContainsKey("application/json"));
    }

    [Fact]
    public async Task TransformAsync_KeepsOnlyJsonContentType_WhenMultiplePresent()
    {
        var responses = new OpenApiResponses();
        responses["200"] = new OpenApiResponse
        {
            Content = new Dictionary<string, OpenApiMediaType>
            {
                ["application/json"] = new OpenApiMediaType(),
                ["text/plain"] = new OpenApiMediaType(),
                ["text/html"] = new OpenApiMediaType(),
                ["application/xml"] = new OpenApiMediaType()
            }
        };
        var operation = new OpenApiOperation { Responses = responses };
        var document = new OpenApiDocument();
        document.Paths["/api/test"] = CreatePathItem(HttpMethod.Get, operation);

        await _sut.TransformAsync(document, CreateContext(), CancellationToken.None);

        var response = (OpenApiResponse)operation.Responses["200"];
        Assert.Single(response.Content!);
        Assert.True(response.Content!.ContainsKey("application/json"));
    }

    [Fact]
    public async Task TransformAsync_WithNullOperations_DoesNotThrow()
    {
        var document = new OpenApiDocument();
        document.Paths["/api/test"] = new OpenApiPathItem();

        await _sut.TransformAsync(document, CreateContext(), CancellationToken.None);
        Assert.True(true);
    }

    [Fact]
    public async Task TransformAsync_WithNullRequestBody_DoesNotThrow()
    {
        var operation = new OpenApiOperation { RequestBody = null };
        var document = new OpenApiDocument();
        document.Paths["/api/test"] = CreatePathItem(HttpMethod.Get, operation);

        await _sut.TransformAsync(document, CreateContext(), CancellationToken.None);
        Assert.True(true);
    }

    [Fact]
    public async Task TransformAsync_WithNullResponses_DoesNotThrow()
    {
        var operation = new OpenApiOperation();
        var document = new OpenApiDocument();
        document.Paths["/api/test"] = CreatePathItem(HttpMethod.Get, operation);

        await _sut.TransformAsync(document, CreateContext(), CancellationToken.None);
        Assert.True(true);
    }

    [Fact]
    public async Task TransformAsync_WithOnlyJsonContent_LeavesItIntact()
    {
        var responses = new OpenApiResponses();
        responses["200"] = new OpenApiResponse
        {
            Content = new Dictionary<string, OpenApiMediaType>
            {
                ["application/json"] = new OpenApiMediaType()
            }
        };
        var operation = new OpenApiOperation { Responses = responses };
        var document = new OpenApiDocument();
        document.Paths["/api/test"] = CreatePathItem(HttpMethod.Get, operation);

        await _sut.TransformAsync(document, CreateContext(), CancellationToken.None);

        var response = (OpenApiResponse)operation.Responses["200"];
        Assert.Single(response.Content!);
    }
}
