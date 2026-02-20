using Demarbit.Shared.Api.Configuration;

namespace Demarbit.Shared.Api.Tests.Configuration;

public class SecurityHeadersOptionsTests
{
    private readonly SecurityHeadersOptions _sut = new();

    [Fact]
    public void XContentTypeOptions_DefaultsToNosniff()
    {
        Assert.Equal("nosniff", _sut.XContentTypeOptions);
    }

    [Fact]
    public void XFrameOptions_DefaultsToDeny()
    {
        Assert.Equal("DENY", _sut.XFrameOptions);
    }

    [Fact]
    public void ReferrerPolicy_DefaultsToStrictOriginWhenCrossOrigin()
    {
        Assert.Equal("strict-origin-when-cross-origin", _sut.ReferrerPolicy);
    }

    [Fact]
    public void PermissionsPolicy_DefaultsToRestrictive()
    {
        Assert.Equal("geolocation=(), microphone=(), camera=()", _sut.PermissionsPolicy);
    }

    [Fact]
    public void ContentSecurityPolicy_DefaultsToRestrictive()
    {
        Assert.Equal("default-src 'none'; frame-ancestors 'none'", _sut.ContentSecurityPolicy);
    }

    [Fact]
    public void StrictTransportSecurity_DefaultsToOneYear()
    {
        Assert.Equal("max-age=31536000; includeSubDomains", _sut.StrictTransportSecurity);
    }

    [Fact]
    public void XPermittedCrossDomainPolicies_DefaultsToNone()
    {
        Assert.Equal("none", _sut.XPermittedCrossDomainPolicies);
    }

    [Fact]
    public void AllHeaders_CanBeSetToNull()
    {
        _sut.XContentTypeOptions = null;
        _sut.XFrameOptions = null;
        _sut.ReferrerPolicy = null;
        _sut.PermissionsPolicy = null;
        _sut.ContentSecurityPolicy = null;
        _sut.StrictTransportSecurity = null;
        _sut.XPermittedCrossDomainPolicies = null;

        Assert.Null(_sut.XContentTypeOptions);
        Assert.Null(_sut.XFrameOptions);
        Assert.Null(_sut.ReferrerPolicy);
        Assert.Null(_sut.PermissionsPolicy);
        Assert.Null(_sut.ContentSecurityPolicy);
        Assert.Null(_sut.StrictTransportSecurity);
        Assert.Null(_sut.XPermittedCrossDomainPolicies);
    }
}
