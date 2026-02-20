using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace Demarbit.Shared.Api.OpenApi.Transformers;

/// <summary>
/// OpenAPI document transformer that fixes schema generation for the
/// <c>Optional&lt;T&gt;</c> type from <c>Demarbit.Shared.Application</c>.
/// <para>
/// By default, ASP.NET Core's OpenAPI generator creates <c>OptionalOfString</c>,
/// <c>OptionalOfInt32</c>, etc. schemas with a nested <c>value</c> property.
/// This transformer inlines the inner type directly and marks the property as optional
/// (not required), which is the correct representation for PATCH semantics — the
/// property is either absent (not sent) or present with a value.
/// </para>
/// </summary>
public class OptionalSchemaDocumentTransformer : IOpenApiDocumentTransformer
{
    /// <inheritdoc/>
    public Task TransformAsync(
        OpenApiDocument document,
        OpenApiDocumentTransformerContext context,
        CancellationToken cancellationToken)
    {
        if (document.Components?.Schemas == null)
            return Task.CompletedTask;

        // Step 1: Find all OptionalOf* schemas and extract their inner type information
        var optionalSchemaInnerTypes = new Dictionary<string, InnerTypeInfo>();

        foreach (var (schemaName, schemaInterface) in document.Components.Schemas)
        {
            if (!schemaName.StartsWith("OptionalOf", StringComparison.Ordinal))
                continue;

            if (schemaInterface is not OpenApiSchema schema)
                continue;

            // Extract the inner type from the "value" property
            if (schema.Properties?.TryGetValue("value", out var valueSchema) == true &&
                valueSchema is OpenApiSchema innerSchema)
            {
                optionalSchemaInnerTypes[schemaName] = new InnerTypeInfo
                {
                    Type = innerSchema.Type,
                    Format = innerSchema.Format,
                    Items = innerSchema.Items
                };
            }
        }

        var optionalSchemaNames = optionalSchemaInnerTypes.Keys.ToHashSet();

        // Step 2: Process all schemas - replace references and remove from required
        foreach (var (_, schemaInterface) in document.Components.Schemas)
        {
            if (schemaInterface is OpenApiSchema schema)
            {
                ProcessSchemaProperties(schema, optionalSchemaNames, optionalSchemaInnerTypes);
            }
        }

        // Step 3: Process inline schemas in operations
        foreach (var path in document.Paths.Values)
        {
            ProcessOpenApiPathItem(path, optionalSchemaNames, optionalSchemaInnerTypes);
        }

        // Step 4: Remove the OptionalOf* schemas entirely
        foreach (var schemaName in optionalSchemaNames)
        {
            document.Components.Schemas.Remove(schemaName);
        }

        return Task.CompletedTask;
    }

    private static void ProcessSchemaProperties(
        OpenApiSchema schema,
        HashSet<string> optionalSchemaNames,
        Dictionary<string, InnerTypeInfo> optionalSchemaInnerTypes)
    {
        if (schema.Properties == null)
            return;

        var propertiesToReplace = new Dictionary<string, OpenApiSchema>();
        var propertiesToRemoveFromRequired = new List<string>();

        foreach (var (propName, propSchemaInterface) in schema.Properties)
        {
            string? refId = null;

            // Check if this property references an Optional schema
            if (propSchemaInterface is OpenApiSchemaReference schemaRef)
            {
                refId = schemaRef.Reference?.Id;
            }

            if (refId != null && optionalSchemaNames.Contains(refId))
            {
                propertiesToRemoveFromRequired.Add(propName);

                // Create inline schema from the extracted inner type info
                if (optionalSchemaInnerTypes.TryGetValue(refId, out var innerTypeInfo))
                {
                    var inlineSchema = new OpenApiSchema
                    {
                        Type = innerTypeInfo.Type,
                        Format = innerTypeInfo.Format,
                        Items = innerTypeInfo.Items
                    };

                    propertiesToReplace[propName] = inlineSchema;
                }
            }

            // Recursively process nested schemas
            if (propSchemaInterface is OpenApiSchema nestedSchema)
            {
                ProcessSchemaProperties(nestedSchema, optionalSchemaNames, optionalSchemaInnerTypes);
            }
        }

        // Replace the references with inline schemas
        foreach (var (propName, inlineSchema) in propertiesToReplace)
        {
            schema.Properties[propName] = inlineSchema;
        }

        // Remove from required
        if (schema.Required != null)
        {
            foreach (var propName in propertiesToRemoveFromRequired)
            {
                schema.Required.Remove(propName);
            }
        }
    }

    private static void ProcessOpenApiPathItem(IOpenApiPathItem path,
        HashSet<string> optionalSchemaNames,
        Dictionary<string, InnerTypeInfo> optionalSchemaInnerTypes)
    {
        if (path.Operations == null) return;

        foreach (var operation in path.Operations.Values)
        {
            ProcessOperation(operation, optionalSchemaNames, optionalSchemaInnerTypes);
        }
    }

    private static void ProcessOperation(
        OpenApiOperation operation,
        HashSet<string> optionalSchemaNames,
        Dictionary<string, InnerTypeInfo> optionalSchemaInnerTypes)
    {
        if (operation.RequestBody?.Content != null)
        {
            foreach (var content in operation.RequestBody.Content.Values)
            {
                if (content.Schema is OpenApiSchema schema)
                {
                    ProcessSchemaProperties(schema, optionalSchemaNames, optionalSchemaInnerTypes);
                }
            }
        }

        if (operation.Responses == null) return;

        foreach (var response in operation.Responses.Values)
        {
            ProcessResponseSchemas(response, optionalSchemaNames, optionalSchemaInnerTypes);
        }
    }

    private static void ProcessResponseSchemas(IOpenApiResponse response,
        HashSet<string> optionalSchemaNames,
        Dictionary<string, InnerTypeInfo> optionalSchemaInnerTypes)
    {
        if (response.Content == null) return;

        foreach (var content in response.Content.Values)
        {
            if (content.Schema is OpenApiSchema schema)
            {
                ProcessSchemaProperties(schema, optionalSchemaNames, optionalSchemaInnerTypes);
            }
        }
    }

    private sealed class InnerTypeInfo
    {
        public JsonSchemaType? Type { get; init; }
        public string? Format { get; init; }
        public IOpenApiSchema? Items { get; init; }
    }
}