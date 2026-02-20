using Demarbit.Shared.Api.Constants;

namespace Demarbit.Shared.Api.Tests.Constants;

public class HttpHeadersTests
{
    [Fact]
    public void CorrelationId_HasCorrectValue()
    {
        Assert.Equal("X-Correlation-ID", HttpHeaders.CorrelationId);
    }

    [Fact]
    public void XContentTypeOptions_HasCorrectValue()
    {
        Assert.Equal("X-Content-Type-Options", HttpHeaders.XContentTypeOptions);
    }

    [Fact]
    public void XFrameOptions_HasCorrectValue()
    {
        Assert.Equal("X-Frame-Options", HttpHeaders.XFrameOptions);
    }

    [Fact]
    public void ReferrerPolicy_HasCorrectValue()
    {
        Assert.Equal("Referrer-Policy", HttpHeaders.ReferrerPolicy);
    }

    [Fact]
    public void PermissionsPolicy_HasCorrectValue()
    {
        Assert.Equal("Permissions-Policy", HttpHeaders.PermissionsPolicy);
    }

    [Fact]
    public void ContentSecurityPolicy_HasCorrectValue()
    {
        Assert.Equal("Content-Security-Policy", HttpHeaders.ContentSecurityPolicy);
    }

    [Fact]
    public void StrictTransportSecurity_HasCorrectValue()
    {
        Assert.Equal("Strict-Transport-Security", HttpHeaders.StrictTransportSecurity);
    }

    [Fact]
    public void XPermittedCrossDomainPolicies_HasCorrectValue()
    {
        Assert.Equal("X-Permitted-Cross-Domain-Policies", HttpHeaders.XPermittedCrossDomainPolicies);
    }
}
