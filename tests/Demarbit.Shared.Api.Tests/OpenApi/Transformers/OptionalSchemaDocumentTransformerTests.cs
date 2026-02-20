using Demarbit.Shared.Api.OpenApi.Transformers;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi;

namespace Demarbit.Shared.Api.Tests.OpenApi.Transformers;

public class OptionalSchemaDocumentTransformerTests
{
    private readonly OptionalSchemaDocumentTransformer _sut = new();

    private static OpenApiDocumentTransformerContext CreateContext()
    {
        return new OpenApiDocumentTransformerContext
        {
            DocumentName = "test",
            DescriptionGroups = [],
            ApplicationServices = new ServiceCollection().BuildServiceProvider()
        };
    }

    [Fact]
    public async Task TransformAsync_RemovesOptionalOfSchemas_FromComponents()
    {
        var document = CreateDocumentWithOptionalSchema("OptionalOfString", JsonSchemaType.String);

        await _sut.TransformAsync(document, CreateContext(), CancellationToken.None);

        Assert.False(document.Components!.Schemas!.ContainsKey("OptionalOfString"));
    }

    [Fact]
    public async Task TransformAsync_ReplacesReferenceWithInlineSchema()
    {
        var document = CreateDocumentWithOptionalSchema("OptionalOfString", JsonSchemaType.String);
        // Add a parent schema that references OptionalOfString
        var parentSchema = new OpenApiSchema
        {
            Properties = new Dictionary<string, IOpenApiSchema>
            {
                ["name"] = new OpenApiSchemaReference("OptionalOfString", document)
            },
            Required = new HashSet<string> { "name" }
        };
        document.Components!.Schemas!["UpdateCommand"] = parentSchema;

        await _sut.TransformAsync(document, CreateContext(), CancellationToken.None);

        // The reference should be replaced with an inline schema
        var updatedProp = parentSchema.Properties["name"];
        Assert.IsType<OpenApiSchema>(updatedProp);
        var inlineSchema = (OpenApiSchema)updatedProp;
        Assert.Equal(JsonSchemaType.String, inlineSchema.Type);
        // Should be removed from required
        Assert.DoesNotContain("name", parentSchema.Required);
    }

    [Fact]
    public async Task TransformAsync_WithNullComponents_DoesNotThrow()
    {
        var document = new OpenApiDocument();

        await _sut.TransformAsync(document, CreateContext(), CancellationToken.None);
        Assert.True(true);
    }

    [Fact]
    public async Task TransformAsync_WithNullSchemas_DoesNotThrow()
    {
        var document = new OpenApiDocument
        {
            Components = new OpenApiComponents()
        };

        await _sut.TransformAsync(document, CreateContext(), CancellationToken.None);
        Assert.True(true);
    }

    [Fact]
    public async Task TransformAsync_WithNoOptionalSchemas_LeavesDocumentUnchanged()
    {
        var document = new OpenApiDocument
        {
            Components = new OpenApiComponents
            {
                Schemas = new Dictionary<string, IOpenApiSchema>
                {
                    ["RegularSchema"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.Object,
                        Properties = new Dictionary<string, IOpenApiSchema>
                        {
                            ["id"] = new OpenApiSchema { Type = JsonSchemaType.Integer }
                        }
                    }
                }
            },
            Paths = new OpenApiPaths()
        };

        await _sut.TransformAsync(document, CreateContext(), CancellationToken.None);

        Assert.True(document.Components.Schemas.ContainsKey("RegularSchema"));
    }

    [Fact]
    public async Task TransformAsync_WithIntegerOptional_ExtractsCorrectType()
    {
        var document = CreateDocumentWithOptionalSchema("OptionalOfInt32", JsonSchemaType.Integer, "int32");
        var parentSchema = new OpenApiSchema
        {
            Properties = new Dictionary<string, IOpenApiSchema>
            {
                ["count"] = new OpenApiSchemaReference("OptionalOfInt32", document)
            }
        };
        document.Components!.Schemas!["UpdateCommand"] = parentSchema;

        await _sut.TransformAsync(document, CreateContext(), CancellationToken.None);

        var inlineSchema = (OpenApiSchema)parentSchema.Properties["count"];
        Assert.Equal(JsonSchemaType.Integer, inlineSchema.Type);
        Assert.Equal("int32", inlineSchema.Format);
    }

    [Fact]
    public async Task TransformAsync_RemovesMultipleOptionalSchemas()
    {
        var document = new OpenApiDocument
        {
            Components = new OpenApiComponents
            {
                Schemas = new Dictionary<string, IOpenApiSchema>
                {
                    ["OptionalOfString"] = new OpenApiSchema
                    {
                        Properties = new Dictionary<string, IOpenApiSchema>
                        {
                            ["value"] = new OpenApiSchema { Type = JsonSchemaType.String }
                        }
                    },
                    ["OptionalOfInt32"] = new OpenApiSchema
                    {
                        Properties = new Dictionary<string, IOpenApiSchema>
                        {
                            ["value"] = new OpenApiSchema { Type = JsonSchemaType.Integer, Format = "int32" }
                        }
                    },
                    ["RegularSchema"] = new OpenApiSchema { Type = JsonSchemaType.Object }
                }
            },
            Paths = new OpenApiPaths()
        };

        await _sut.TransformAsync(document, CreateContext(), CancellationToken.None);

        Assert.False(document.Components.Schemas.ContainsKey("OptionalOfString"));
        Assert.False(document.Components.Schemas.ContainsKey("OptionalOfInt32"));
        Assert.True(document.Components.Schemas.ContainsKey("RegularSchema"));
    }

    private static OpenApiDocument CreateDocumentWithOptionalSchema(
        string schemaName, JsonSchemaType type, string? format = null)
    {
        var document = new OpenApiDocument
        {
            Components = new OpenApiComponents
            {
                Schemas = new Dictionary<string, IOpenApiSchema>
                {
                    [schemaName] = new OpenApiSchema
                    {
                        Properties = new Dictionary<string, IOpenApiSchema>
                        {
                            ["value"] = new OpenApiSchema
                            {
                                Type = type,
                                Format = format
                            }
                        }
                    }
                }
            },
            Paths = new OpenApiPaths()
        };
        return document;
    }
}
