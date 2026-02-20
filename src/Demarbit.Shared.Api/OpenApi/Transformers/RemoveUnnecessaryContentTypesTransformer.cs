using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace Demarbit.Shared.Api.OpenApi.Transformers;

/// <summary>
/// OpenAPI document transformer that removes non-JSON content types from request bodies
/// and responses. Keeps only <c>application/json</c>.
/// <para>
/// ASP.NET Core's OpenAPI generator often includes <c>text/plain</c>,
/// <c>application/*+json</c>, and other content types that JSON APIs don't need.
/// This transformer cleans up the spec to reflect what the API actually accepts/returns.
/// </para>
/// </summary>
public class RemoveUnnecessaryContentTypesTransformer : IOpenApiDocumentTransformer
{
    /// <summary>
    /// 
    /// </summary>
    /// <param name="document"></param>
    /// <param name="context"></param>
    /// <param name="cancellationToken"></param>
    /// <returns></returns>
    public Task TransformAsync(OpenApiDocument document, OpenApiDocumentTransformerContext context,
        CancellationToken cancellationToken)
    {
        foreach (var pathItem in document.Paths.Values)
        {
            if (pathItem.Operations is null) continue;

            foreach (var operation in pathItem.Operations.Values)
            {
                // Clean up request body content types
                CleanupRequestBody(operation.RequestBody);

                if (operation.Responses is null) continue;

                // Clean up response content types
                foreach (var response in operation.Responses.Values)
                {
                    CleanupResponse(response);
                }
            }
        }

        return Task.CompletedTask;
    }

    private static void CleanupRequestBody(IOpenApiRequestBody? body)
    {
        if (body?.Content is null) return;

        var contentsToRemove = body.Content.Where(c => c.Key != "application/json");
        foreach (var contentToRemove in contentsToRemove)
            body.Content.Remove(contentToRemove);
    }

    private static void CleanupResponse(IOpenApiResponse? response)
    {
        if (response?.Content is null) return;

        var contentsToRemove = response.Content.Where(c => c.Key != "application/json");
        foreach (var contentToRemove in contentsToRemove)
            response.Content.Remove(contentToRemove);
    }
}