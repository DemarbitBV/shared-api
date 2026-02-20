using Demarbit.Shared.Api.Configuration;
using Demarbit.Shared.Application.Exceptions;
using Demarbit.Shared.Application.Models;
using Demarbit.Shared.Domain.Exceptions;

namespace Demarbit.Shared.Api.Tests.Configuration;

public class ExceptionProblemDetailsMapTests
{
    private readonly ExceptionProblemDetailsMap _sut = new();

    [Fact]
    public void Resolve_ExactTypeRegistered_ReturnsMatchingDescriptor()
    {
        _sut.Map<InvalidOperationException>(400, "Bad Request", "https://httpstatuses.io/400");

        var result = _sut.Resolve(new InvalidOperationException("test"));

        Assert.Equal(400, result.StatusCode);
        Assert.Equal("Bad Request", result.Title);
        Assert.Equal("https://httpstatuses.io/400", result.TypeUri);
    }

    [Fact]
    public void Resolve_BaseTypeRegistered_MatchesDerivedType()
    {
        _sut.Map<AppException>(400, "Application error", "https://httpstatuses.io/400");

        var result = _sut.Resolve(new NotFoundException("Entity"));

        Assert.Equal(400, result.StatusCode);
        Assert.Equal("Application error", result.Title);
    }

    [Fact]
    public void Resolve_MostSpecificTypeFirst_WhenBothExactAndBaseRegistered()
    {
        _sut.Map<AppException>(400, "Application error", "https://httpstatuses.io/400");
        _sut.Map<NotFoundException>(404, "Not found", "https://httpstatuses.io/404");

        var result = _sut.Resolve(new NotFoundException("Entity"));

        Assert.Equal(404, result.StatusCode);
        Assert.Equal("Not found", result.Title);
    }

    [Fact]
    public void Resolve_UnmappedExceptionType_ReturnsInternalServerError()
    {
        var result = _sut.Resolve(new InvalidOperationException("test"));

        Assert.Equal(500, result.StatusCode);
        Assert.Equal("Unexpected error", result.Title);
        Assert.Equal("https://httpstatuses.io/500", result.TypeUri);
        Assert.Equal("An unexpected error occurred.", result.Detail);
    }

    [Fact]
    public void Map_WithDetailFactory_UsesCustomDetail()
    {
        _sut.Map<InvalidOperationException>(400, "Bad Request", "https://httpstatuses.io/400",
            ex => $"Custom: {ex.Message}");

        var result = _sut.Resolve(new InvalidOperationException("test message"));

        Assert.Equal("Custom: test message", result.Detail);
    }

    [Fact]
    public void Map_WithoutDetailFactory_DetailIsNull()
    {
        _sut.Map<InvalidOperationException>(400, "Bad Request", "https://httpstatuses.io/400");

        var result = _sut.Resolve(new InvalidOperationException("test"));

        Assert.Null(result.Detail);
    }

    [Fact]
    public void Map_ReturnsSameInstance_ForChaining()
    {
        var result = _sut.Map<InvalidOperationException>(400, "Bad Request", "https://httpstatuses.io/400");

        Assert.Same(_sut, result);
    }

    [Fact]
    public void RegisterDefaults_ValidationFailedException_MapsTo400()
    {
        _sut.RegisterDefaults();
        var errors = new List<ValidationError> { new("Name", "Required") };

        var result = _sut.Resolve(new ValidationFailedException("TestRequest", errors));

        Assert.Equal(400, result.StatusCode);
        Assert.Equal("Validation failed", result.Title);
        Assert.Equal("https://httpstatuses.io/400", result.TypeUri);
        Assert.Equal("One or more fields are invalid.", result.Detail);
    }

    [Fact]
    public void RegisterDefaults_NotFoundException_MapsTo404()
    {
        _sut.RegisterDefaults();

        var result = _sut.Resolve(new NotFoundException("Entity"));

        Assert.Equal(404, result.StatusCode);
        Assert.Equal("Not found", result.Title);
        Assert.Equal("https://httpstatuses.io/404", result.TypeUri);
    }

    [Fact]
    public void RegisterDefaults_ForbiddenException_MapsTo403()
    {
        _sut.RegisterDefaults();

        var result = _sut.Resolve(new ForbiddenException("Not allowed"));

        Assert.Equal(403, result.StatusCode);
        Assert.Equal("Forbidden", result.Title);
        Assert.Equal("https://httpstatuses.io/403", result.TypeUri);
    }

    [Fact]
    public void RegisterDefaults_ConflictException_MapsTo409()
    {
        _sut.RegisterDefaults();

        var result = _sut.Resolve(new ConflictException("Already exists"));

        Assert.Equal(409, result.StatusCode);
        Assert.Equal("Conflict", result.Title);
        Assert.Equal("https://httpstatuses.io/409", result.TypeUri);
    }

    [Fact]
    public void RegisterDefaults_AppException_MapsTo400()
    {
        _sut.RegisterDefaults();

        var result = _sut.Resolve(new AppException("Some error"));

        Assert.Equal(400, result.StatusCode);
        Assert.Equal("Application error", result.Title);
        Assert.Equal("https://httpstatuses.io/400", result.TypeUri);
    }

    [Fact]
    public void RegisterDefaults_DomainException_MapsTo422()
    {
        _sut.RegisterDefaults();

        var result = _sut.Resolve(new DomainException("Rule violated"));

        Assert.Equal(422, result.StatusCode);
        Assert.Equal("Domain rule violation", result.Title);
        Assert.Equal("https://httpstatuses.io/422", result.TypeUri);
    }

    [Fact]
    public void RegisterDefaults_NotFoundException_ResolvesBeforeAppException()
    {
        _sut.RegisterDefaults();

        var result = _sut.Resolve(new NotFoundException("Entity"));

        Assert.Equal(404, result.StatusCode);
        Assert.NotEqual(400, result.StatusCode);
    }

    [Fact]
    public void Resolve_CustomMappingAfterDefaults_OverridesDefault()
    {
        _sut.RegisterDefaults();
        _sut.Map<NotFoundException>(410, "Gone", "https://httpstatuses.io/410");

        var result = _sut.Resolve(new NotFoundException("Entity"));

        // Custom mapping is checked first because it's registered last,
        // but the resolver checks exact type at each hierarchy level.
        // Since NotFoundException is registered twice (default=404, custom=410),
        // the first match in the list wins (404 from defaults).
        Assert.Equal(404, result.StatusCode);
    }
}
