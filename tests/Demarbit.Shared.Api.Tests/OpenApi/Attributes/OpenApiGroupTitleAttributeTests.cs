using Demarbit.Shared.Api.OpenApi.Attributes;

namespace Demarbit.Shared.Api.Tests.OpenApi.Attributes;

public class OpenApiGroupTitleAttributeTests
{
    [Fact]
    public void Title_IsSetFromConstructor()
    {
        var attribute = new OpenApiGroupTitleAttribute("Client Management");

        Assert.Equal("Client Management", attribute.Title);
    }

    [Fact]
    public void Attribute_TargetsClasses()
    {
        var usage = (AttributeUsageAttribute)Attribute.GetCustomAttribute(
            typeof(OpenApiGroupTitleAttribute), typeof(AttributeUsageAttribute))!;

        Assert.Equal(AttributeTargets.Class, usage.ValidOn);
    }
}
