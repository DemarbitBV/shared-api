using Microsoft.AspNetCore.OpenApi;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi;

namespace Demarbit.Shared.Api.OpenApi.Transformers;

/// <summary>
/// OpenAPI Document Transformer that applies the Group Title attribute to the OpenAPI document
/// 
/// </summary>
public class CustomTitleTransformer(IOptions<Demarbit.Shared.Api.Options.OpenApiOptions> options)
    : IOpenApiDocumentTransformer
{
    private readonly string _applicationName = options.Value.ApplicationName;

    /// <summary>
    /// 
    /// </summary>
    /// <param name="document"></param>
    /// <param name="context"></param>
    /// <param name="cancellationToken"></param>
    /// <returns></returns>
    public Task TransformAsync(OpenApiDocument document, OpenApiDocumentTransformerContext context, CancellationToken cancellationToken)
    {
        // Get the document name (group name) from context
        var documentName = context.DocumentName;

        var documentNameParts = documentName.Split('.', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        if (documentNameParts.Length < 2)
        {
            var groupTitle = TransformWithUppercaseFirst(documentNameParts[0]);

            document.Info.Title = $"{_applicationName} | {groupTitle}";
        }
        else
        {
            var mainGroupTitle = TransformWithUppercaseFirst(documentNameParts[0]);
            var secondaryGroupTitle = string.Join(" ", documentNameParts[1..].Select(TransformWithUppercaseFirst));

            document.Info.Title = $"{_applicationName} | {secondaryGroupTitle} ({mainGroupTitle})";
        }

        return Task.CompletedTask;
    }

    private static string TransformWithUppercaseFirst(string input)
    {
        if (string.IsNullOrEmpty(input)) return input;

        return char.ToUpper(input[0]) + input[1..];
    }
}