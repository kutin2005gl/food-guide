using System.Net;
using System.Text;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace WebAPI.Tests;

public sealed class CorsTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string DefaultOrigin = "http://localhost:5110";
    private const string AllowOriginHeader = "Access-Control-Allow-Origin";

    [Fact]
    public async Task PreflightAllowsDefaultOrigin()
    {
        using var client = factory.CreateClient();
        using var response = await SendPreflightAsync(client, DefaultOrigin);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(DefaultOrigin, Assert.Single(response.Headers.GetValues(AllowOriginHeader)));
    }

    [Fact]
    public async Task PreflightOmitsAllowOriginForUnlistedOrigin()
    {
        using var client = factory.CreateClient();
        using var response = await SendPreflightAsync(client, "https://other.example");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.False(response.Headers.Contains(AllowOriginHeader));
    }

    [Fact]
    public async Task IndexedConfigurationReplacesDefaultOrigin()
    {
        const string configuredOrigin = "https://admin.example";
        using var configuredFactory = new ApiFactory(config => config.AddInMemoryCollection(
            new Dictionary<string, string?> { ["Cors:AllowedOrigins:0"] = configuredOrigin }));
        using var client = configuredFactory.CreateClient();
        using var allowed = await SendPreflightAsync(client, configuredOrigin);
        using var denied = await SendPreflightAsync(client, DefaultOrigin);

        Assert.Equal(configuredOrigin, Assert.Single(allowed.Headers.GetValues(AllowOriginHeader)));
        Assert.False(denied.Headers.Contains(AllowOriginHeader));
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("""{"Cors":{"AllowedOrigins":[]}}""")]
    public async Task PreflightOmitsAllowOriginWhenAllowlistIsMissingOrEmpty(string settings)
    {
        using var configuredFactory = new ApiFactory(config =>
        {
            config.Sources.Clear();
            config.AddJsonStream(new MemoryStream(Encoding.UTF8.GetBytes(settings)));
        });
        using var client = configuredFactory.CreateClient();
        using var response = await SendPreflightAsync(client, DefaultOrigin);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.False(response.Headers.Contains(AllowOriginHeader));
    }

    [Theory]
    [InlineData("*")]
    [InlineData("https://*.example.com")]
    [InlineData("/relative")]
    [InlineData("ftp://example.com")]
    [InlineData("https://example.com/")]
    [InlineData("https://example.com/path")]
    [InlineData("https://example.com?query")]
    [InlineData("https://example.com#fragment")]
    [InlineData("https://user@example.com")]
    public void StartupRejectsInvalidOrigin(string origin)
    {
        using var configuredFactory = new ApiFactory(config => config.AddInMemoryCollection(
            new Dictionary<string, string?> { ["Cors:AllowedOrigins:0"] = origin }));

        var exception = Assert.Throws<InvalidOperationException>(() => configuredFactory.CreateClient());

        Assert.Contains("Cors:AllowedOrigins:0 must be an absolute HTTP or HTTPS origin", exception.Message);
    }

    private static async Task<HttpResponseMessage> SendPreflightAsync(HttpClient client, string origin)
    {
        using var request = new HttpRequestMessage(HttpMethod.Options, "/api/poi");
        request.Headers.Add("Origin", origin);
        request.Headers.Add("Access-Control-Request-Method", "GET");
        return await client.SendAsync(request);
    }
}
