namespace Demarbit.Shared.Api.Options;

/// <summary>
/// Customizable OpenAPI document options
/// </summary>
public class OpenApiOptions
{
    /// <summary>
    /// The name of the current application. Will be used in the OpenAPI document title
    /// </summary>
    public string ApplicationName { get; set; } = "API";
}