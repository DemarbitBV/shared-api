using Demarbit.Shared.Api.Configuration;

namespace Demarbit.Shared.Api.Tests.Configuration;

public class ProblemDetailsDescriptorTests
{
    [Fact]
    public void InternalServerError_HasStatusCode500()
    {
        var descriptor = ProblemDetailsDescriptor.InternalServerError;

        Assert.Equal(500, descriptor.StatusCode);
    }

    [Fact]
    public void InternalServerError_HasCorrectTitle()
    {
        var descriptor = ProblemDetailsDescriptor.InternalServerError;

        Assert.Equal("Unexpected error", descriptor.Title);
    }

    [Fact]
    public void InternalServerError_HasCorrectTypeUri()
    {
        var descriptor = ProblemDetailsDescriptor.InternalServerError;

        Assert.Equal("https://httpstatuses.io/500", descriptor.TypeUri);
    }

    [Fact]
    public void InternalServerError_HasCorrectDetail()
    {
        var descriptor = ProblemDetailsDescriptor.InternalServerError;

        Assert.Equal("An unexpected error occurred.", descriptor.Detail);
    }

    [Fact]
    public void Properties_CanBeInitialized()
    {
        var descriptor = new ProblemDetailsDescriptor
        {
            StatusCode = 404,
            Title = "Not Found",
            TypeUri = "https://httpstatuses.io/404",
            Detail = "Resource not found"
        };

        Assert.Equal(404, descriptor.StatusCode);
        Assert.Equal("Not Found", descriptor.Title);
        Assert.Equal("https://httpstatuses.io/404", descriptor.TypeUri);
        Assert.Equal("Resource not found", descriptor.Detail);
    }

    [Fact]
    public void Detail_DefaultsToNull_WhenNotSet()
    {
        var descriptor = new ProblemDetailsDescriptor
        {
            StatusCode = 400,
            Title = "Bad Request",
            TypeUri = "https://httpstatuses.io/400"
        };

        Assert.Null(descriptor.Detail);
    }
}
