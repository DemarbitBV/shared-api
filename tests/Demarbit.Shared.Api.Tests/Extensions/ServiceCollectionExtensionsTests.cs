using Demarbit.Shared.Api.Configuration;
using Demarbit.Shared.Api.Contracts;
using Demarbit.Shared.Api.Extensions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Demarbit.Shared.Api.Tests.Extensions;

public class ServiceCollectionExtensionsTests
{
    [Fact]
    public void AddSharedApi_RegistersCorrelationIdAccessor()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSharedApi();

        Assert.Contains(services, d =>
            d.ServiceType == typeof(ICorrelationIdAccessor)
            && d.Lifetime == ServiceLifetime.Scoped);
    }

    [Fact]
    public void AddSharedApi_RegistersHttpContextAccessor()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSharedApi();

        Assert.Contains(services, d =>
            d.ServiceType == typeof(Microsoft.AspNetCore.Http.IHttpContextAccessor));
    }

    [Fact]
    public void AddSharedApi_RegistersSharedApiOptions()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSharedApi();

        var provider = services.BuildServiceProvider();
        var options = provider.GetService<IOptions<SharedApiOptions>>();

        Assert.NotNull(options?.Value);
    }

    [Fact]
    public void AddSharedApi_RegistersSecurityHeadersOptions()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSharedApi();

        var provider = services.BuildServiceProvider();
        var options = provider.GetService<IOptions<SecurityHeadersOptions>>();

        Assert.NotNull(options?.Value);
        Assert.Equal("nosniff", options!.Value.XContentTypeOptions);
    }

    [Fact]
    public void AddSharedApi_WithCustomConfiguration_AppliesSecurityHeaderChanges()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSharedApi(opt =>
        {
            opt.SecurityHeaders.StrictTransportSecurity = null;
            opt.SecurityHeaders.XFrameOptions = "SAMEORIGIN";
        });

        var provider = services.BuildServiceProvider();
        var options = provider.GetRequiredService<IOptions<SecurityHeadersOptions>>();

        Assert.Null(options.Value.StrictTransportSecurity);
        Assert.Equal("SAMEORIGIN", options.Value.XFrameOptions);
    }

    [Fact]
    public void AddSharedApi_ReturnsServiceCollection_ForChaining()
    {
        var services = new ServiceCollection();
        services.AddLogging();

        var result = services.AddSharedApi();

        Assert.Same(services, result);
    }

    [Fact]
    public void AddSharedApi_WithNullConfigure_UsesDefaults()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSharedApi(configure: null);

        var provider = services.BuildServiceProvider();
        var options = provider.GetRequiredService<IOptions<SecurityHeadersOptions>>();

        Assert.Equal("nosniff", options.Value.XContentTypeOptions);
        Assert.Equal("DENY", options.Value.XFrameOptions);
    }

    [Fact]
    public void AddSharedApi_RegistersHealthChecks()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSharedApi();

        Assert.Contains(services, d =>
            d.ServiceType == typeof(Microsoft.Extensions.Diagnostics.HealthChecks.HealthCheckService));
    }
}
