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

    [Fact]
    public async Task TransformAsync_ReplacesOptionalReferencesInRequestBody()
    {
        var document = CreateDocumentWithOptionalSchema("OptionalOfString", JsonSchemaType.String);
        var requestBodySchema = new OpenApiSchema
        {
            Properties = new Dictionary<string, IOpenApiSchema>
            {
                ["nickname"] = new OpenApiSchemaReference("OptionalOfString", document)
            },
            Required = new HashSet<string> { "nickname" }
        };
        document.Paths.Add("/api/users", new OpenApiPathItem
        {
            Operations = new Dictionary<HttpMethod, OpenApiOperation>
            {
                [HttpMethod.Patch] = new OpenApiOperation
                {
                    RequestBody = new OpenApiRequestBody
                    {
                        Content = new Dictionary<string, OpenApiMediaType>
                        {
                            ["application/json"] = new OpenApiMediaType { Schema = requestBodySchema }
                        }
                    },
                    Responses = new OpenApiResponses()
                }
            }
        });

        await _sut.TransformAsync(document, CreateContext(), CancellationToken.None);

        var updatedProp = requestBodySchema.Properties["nickname"];
        Assert.IsType<OpenApiSchema>(updatedProp);
        var inlineSchema = (OpenApiSchema)updatedProp;
        Assert.Equal(JsonSchemaType.String, inlineSchema.Type);
        Assert.DoesNotContain("nickname", requestBodySchema.Required);
    }

    [Fact]
    public async Task TransformAsync_ReplacesOptionalReferencesInResponseSchema()
    {
        var document = CreateDocumentWithOptionalSchema("OptionalOfInt32", JsonSchemaType.Integer, "int32");
        var responseSchema = new OpenApiSchema
        {
            Properties = new Dictionary<string, IOpenApiSchema>
            {
                ["age"] = new OpenApiSchemaReference("OptionalOfInt32", document)
            }
        };
        document.Paths.Add("/api/users/{id}", new OpenApiPathItem
        {
            Operations = new Dictionary<HttpMethod, OpenApiOperation>
            {
                [HttpMethod.Get] = new OpenApiOperation
                {
                    Responses = new OpenApiResponses
                    {
                        ["200"] = new OpenApiResponse
                        {
                            Content = new Dictionary<string, OpenApiMediaType>
                            {
                                ["application/json"] = new OpenApiMediaType { Schema = responseSchema }
                            }
                        }
                    }
                }
            }
        });

        await _sut.TransformAsync(document, CreateContext(), CancellationToken.None);

        var updatedProp = responseSchema.Properties["age"];
        Assert.IsType<OpenApiSchema>(updatedProp);
        var inlineSchema = (OpenApiSchema)updatedProp;
        Assert.Equal(JsonSchemaType.Integer, inlineSchema.Type);
        Assert.Equal("int32", inlineSchema.Format);
    }

    [Fact]
    public async Task TransformAsync_ProcessesNestedSchemaProperties()
    {
        var document = CreateDocumentWithOptionalSchema("OptionalOfString", JsonSchemaType.String);
        var nestedSchema = new OpenApiSchema
        {
            Properties = new Dictionary<string, IOpenApiSchema>
            {
                ["bio"] = new OpenApiSchemaReference("OptionalOfString", document)
            },
            Required = new HashSet<string> { "bio" }
        };
        var parentSchema = new OpenApiSchema
        {
            Properties = new Dictionary<string, IOpenApiSchema>
            {
                ["profile"] = nestedSchema
            }
        };
        document.Components!.Schemas!["UserCommand"] = parentSchema;

        await _sut.TransformAsync(document, CreateContext(), CancellationToken.None);

        var updatedProp = nestedSchema.Properties["bio"];
        Assert.IsType<OpenApiSchema>(updatedProp);
        Assert.Equal(JsonSchemaType.String, ((OpenApiSchema)updatedProp).Type);
        Assert.DoesNotContain("bio", nestedSchema.Required);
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
