namespace Demarbit.Shared.Api.OpenApi.Attributes;

/// <summary>
/// Assigns a human-readable title to a controller's OpenAPI group.
/// <para>
/// Used by custom document transformers to generate meaningful titles
/// in the OpenAPI spec (e.g. "My API | Client Management").
/// </para>
/// </summary>
/// <example>
/// <code>
/// [ApiExplorerSettings(GroupName = "clients")]
/// [OpenApiGroupTitle("Client Management")]
/// [ApiController]
/// [Route("api/clients")]
/// public class ClientsController : ControllerBase { ... }
/// </code>
/// </example>
[AttributeUsage(AttributeTargets.Class)]
public sealed class OpenApiGroupTitleAttribute(string title) : Attribute
{
    /// <summary>
    /// The human-readable group title.
    /// </summary>
    public string Title { get; } = title;
}