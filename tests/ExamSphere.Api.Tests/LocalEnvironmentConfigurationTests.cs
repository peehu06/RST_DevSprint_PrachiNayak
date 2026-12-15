using ExamSphere.Api.Data;

namespace ExamSphere.Api.Tests;

public sealed class LocalEnvironmentConfigurationTests
{
    [Theory]
    [InlineData("ConnectionStrings__DefaultConnection", "ConnectionStrings:DefaultConnection")]
    [InlineData("Seed__DemoPassword", "Seed:DemoPassword")]
    [InlineData("Jwt__SigningKey", "Jwt:SigningKey")]
    public void MapsEnvironmentStyleKeysToConfigurationPaths(string input, string expected)
    {
        Assert.Equal(expected, LocalEnvironmentConfiguration.NormalizeKey(input));
    }
}
