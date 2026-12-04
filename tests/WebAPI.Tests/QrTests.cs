using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace WebAPI.Tests;

public sealed class QrTests
{
    [Fact]
    public async Task SettingsAndMetadataUseTheConfiguredPublicUrls()
    {
        const string publicUrl = "https://foodguide.example";
        const string downloadUrl = "https://download.example/foodguide";
        await using var factory = new ApiFactory(config => config.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["PublicBaseUrl"] = $" {publicUrl}/ ",
            ["AppDownloadUrl"] = downloadUrl
        }));
        using var client = factory.CreateClient();

        var settings = await client.GetFromJsonAsync<JsonElement>("/api/qr/settings");
        Assert.Equal(publicUrl, settings.GetProperty("publicBaseUrl").GetString());
        Assert.Equal(downloadUrl, settings.GetProperty("appDownloadUrl").GetString());
        Assert.Equal("foodguide://poi/{0}", settings.GetProperty("deepLinkFormat").GetString());

        var metadata = await client.GetFromJsonAsync<JsonElement>("/api/qr/1/metadata");
        Assert.Equal(1, metadata.GetProperty("poiId").GetInt32());
        Assert.Equal($"{publicUrl}/p/1", metadata.GetProperty("landingUrl").GetString());
        Assert.Equal("foodguide://poi/1", metadata.GetProperty("deepLink").GetString());
        Assert.Equal($"{publicUrl}/api/Qr/1", metadata.GetProperty("qrImageUrl").GetString());
        Assert.Equal($"{publicUrl}/api/Qr/1/deep-link", metadata.GetProperty("deepLinkQrImageUrl").GetString());
    }

    [Fact]
    public async Task LandingAndDeepLinkQrImagesReturnDistinctPngs()
    {
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        using var landing = await client.GetAsync("/api/qr/1");
        using var deepLink = await client.GetAsync("/api/qr/1/deep-link");
        byte[] pngSignature = [137, 80, 78, 71, 13, 10, 26, 10];
        foreach (var response in new[] { landing, deepLink })
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal("image/png", response.Content.Headers.ContentType?.MediaType);
            var bytes = await response.Content.ReadAsByteArrayAsync();
            Assert.True(bytes.AsSpan().StartsWith(pngSignature));
        }

        var landingBytes = await landing.Content.ReadAsByteArrayAsync();
        var deepLinkBytes = await deepLink.Content.ReadAsByteArrayAsync();
        Assert.False(landingBytes.AsSpan().SequenceEqual(deepLinkBytes));
    }

    [Theory]
    [InlineData("/api/qr/2147483647")]
    [InlineData("/api/qr/2147483647/deep-link")]
    [InlineData("/api/qr/2147483647/metadata")]
    [InlineData("/p/2147483647")]
    public async Task QrAndLandingRoutesReturnNotFoundForMissingPoi(string path)
    {
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        using var response = await client.GetAsync(path);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
