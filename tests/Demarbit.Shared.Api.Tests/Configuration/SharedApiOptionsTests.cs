using Demarbit.Shared.Api.Configuration;

namespace Demarbit.Shared.Api.Tests.Configuration;

public class SharedApiOptionsTests
{
    [Fact]
    public void ExceptionMapping_IsInitialized()
    {
        var options = new SharedApiOptions();

        Assert.NotNull(options.ExceptionMapping);
    }

    [Fact]
    public void SecurityHeaders_IsInitialized()
    {
        var options = new SharedApiOptions();

        Assert.NotNull(options.SecurityHeaders);
    }

    [Fact]
    public void ExceptionMapping_CanBeReplaced()
    {
        var options = new SharedApiOptions();
        var newMap = new ExceptionProblemDetailsMap();

        options.ExceptionMapping = newMap;

        Assert.Same(newMap, options.ExceptionMapping);
    }

    [Fact]
    public void SecurityHeaders_CanBeReplaced()
    {
        var options = new SharedApiOptions();
        var newHeaders = new SecurityHeadersOptions { XFrameOptions = "SAMEORIGIN" };

        options.SecurityHeaders = newHeaders;

        Assert.Same(newHeaders, options.SecurityHeaders);
        Assert.Equal("SAMEORIGIN", options.SecurityHeaders.XFrameOptions);
    }
}
