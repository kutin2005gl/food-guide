using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace WebAPI.Tests;

public sealed class JwtConfigurationTests
{
    [Theory]
    [InlineData(null, "Production", "Jwt:Key must be configured")]
    [InlineData("too short", "Production", "Jwt:Key must be at least 32")]
    [InlineData("too short", "Development", "Jwt:Key must be at least 32")]
    public void StartupRejectsMissingProductionKeyOrShortKey(string? key, string environment, string message)
    {
        using var factory = new ApiFactory(configuration => configuration.AddInMemoryCollection(
            new Dictionary<string, string?> { ["Jwt:Key"] = key }), environment);
        var exception = Assert.Throws<InvalidOperationException>(() => factory.CreateClient());
        Assert.Contains(message, exception.Message);
    }

    [Fact]
    public async Task DevelopmentStartsWithoutConfiguredKey()
    {
        await using var factory = new ApiFactory(configuration => configuration.AddInMemoryCollection(
            new Dictionary<string, string?> { ["Jwt:Key"] = null, ["SeedAdmin:Password"] = "development-test-password" }), "Development");
        using var client = factory.CreateClient();

        using var login = await client.PostAsJsonAsync("/api/Auth/login",
            new { username = "admin", password = "development-test-password" });

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
    }
}
