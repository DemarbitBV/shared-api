using Demarbit.Shared.Api.Options;

namespace Demarbit.Shared.Api.Tests.Options;

public class OpenApiOptionsTests
{
    [Fact]
    public void ApplicationName_DefaultsToApi()
    {
        var options = new OpenApiOptions();

        Assert.Equal("API", options.ApplicationName);
    }

    [Fact]
    public void ApplicationName_CanBeChanged()
    {
        var options = new OpenApiOptions { ApplicationName = "My Service" };

        Assert.Equal("My Service", options.ApplicationName);
    }
}
