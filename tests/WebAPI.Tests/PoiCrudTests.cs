using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Xunit;

namespace WebAPI.Tests;

public sealed class PoiCrudTests
{
    [Fact]
    public async Task AdminCanCreateReadUpdateAndDeletePoi()
    {
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        await factory.AuthenticateAsAdminAsync(client);

        using var created = await client.PostAsJsonAsync("/api/poi", Poi("New POI"));
        created.EnsureSuccessStatusCode();
        var id = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();

        var read = await client.GetFromJsonAsync<JsonElement>($"/api/poi/{id}");
        Assert.Equal("New POI", read.GetProperty("name").GetString());

        using var updated = await client.PutAsJsonAsync($"/api/poi/{id}", Poi("Renamed POI"));
        updated.EnsureSuccessStatusCode();
        read = await client.GetFromJsonAsync<JsonElement>($"/api/poi/{id}");
        Assert.Equal("Renamed POI", read.GetProperty("name").GetString());

        using var deleted = await client.DeleteAsync($"/api/poi/{id}");
        deleted.EnsureSuccessStatusCode();
        using var missing = await client.GetAsync($"/api/poi/{id}");
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    [Fact]
    public async Task UploadedPoiImageIsServedAndAppearsOnThePoi()
    {
        await using var factory = new ApiFactory();
        await using var app = factory.WithWebHostBuilder(builder => builder.UseWebRoot(factory.TemporaryWebRoot));
        using var admin = app.CreateClient();
        using var guest = app.CreateClient();
        await factory.AuthenticateAsAdminAsync(admin);

        const string path = "/api/poi/1";
        var png = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+aHCkAAAAASUVORK5CYII=");
        using var form = new MultipartFormDataContent();
        var file = new ByteArrayContent(png);
        file.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        form.Add(file, "file", "fixture.bin");

        using var uploaded = await admin.PostAsync($"{path}/upload-image", form);
        Assert.Equal(HttpStatusCode.OK, uploaded.StatusCode);
        var response = await uploaded.Content.ReadFromJsonAsync<JsonElement>();
        var imageUrl = response.GetProperty("imageUrl").GetString();
        Assert.NotNull(imageUrl);
        Assert.Equal("/images/pois/poi_1.png", new Uri(imageUrl).AbsolutePath);

        var poi = await guest.GetFromJsonAsync<JsonElement>(path);
        Assert.Equal(imageUrl, poi.GetProperty("imageUrl").GetString());
        using var image = await guest.GetAsync(imageUrl);
        Assert.Equal(HttpStatusCode.OK, image.StatusCode);
        Assert.Equal("image/png", image.Content.Headers.ContentType?.MediaType);
        Assert.Equal("nosniff", Assert.Single(image.Headers.GetValues("X-Content-Type-Options")));
        Assert.Equal(png, await image.Content.ReadAsByteArrayAsync());
    }

    [Fact]
    public async Task UploadRejectsNonImageBytesAndKeepsExistingPoiImage()
    {
        await using var factory = new ApiFactory();
        await using var app = factory.WithWebHostBuilder(builder => builder.UseWebRoot(factory.TemporaryWebRoot));
        using var admin = app.CreateClient();
        await factory.AuthenticateAsAdminAsync(admin);

        const string path = "/api/poi/1";
        var original = await admin.GetFromJsonAsync<JsonElement>(path);
        using var form = new MultipartFormDataContent();
        var file = new StringContent("This file is a document.");
        file.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        form.Add(file, "file", "fixture.png");

        using var uploaded = await admin.PostAsync($"{path}/upload-image", form);
        Assert.Equal(HttpStatusCode.BadRequest, uploaded.StatusCode);

        var poi = await admin.GetFromJsonAsync<JsonElement>(path);
        Assert.Equal(original.GetProperty("imagePath").GetString(), poi.GetProperty("imagePath").GetString());
        Assert.Empty(Directory.EnumerateFiles(factory.TemporaryWebRoot, "*", SearchOption.AllDirectories));
    }

    [Fact]
    public async Task StaticPoiImageDirectoryServesOnlyAllowedImageExtensions()
    {
        await using var factory = new ApiFactory();
        await using var app = factory.WithWebHostBuilder(builder => builder.UseWebRoot(factory.TemporaryWebRoot));
        var imageDirectory = Path.Combine(factory.TemporaryWebRoot, "images", "pois");
        Directory.CreateDirectory(imageDirectory);
        await File.WriteAllTextAsync(Path.Combine(imageDirectory, "fixture.txt"), "Sample document.");
        using var guest = app.CreateClient();

        using var document = await guest.GetAsync("/images/pois/fixture.txt");
        Assert.Equal(HttpStatusCode.NotFound, document.StatusCode);
    }

    [Theory]
    [InlineData(160, 106.7, 30)]
    [InlineData(-90.1, 106.7, 30)]
    [InlineData(10.7, 180.1, 30)]
    [InlineData(10.7, 106.7, -1)]
    public async Task InvalidCoordinatesOrRadiusAreRejectedAndNotSaved(double latitude, double longitude, double radius)
    {
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        await factory.AuthenticateAsAdminAsync(client);
        var before = await client.GetStringAsync("/api/poi");
        var invalid = Poi("Invalid POI", latitude, longitude, radius);

        using var created = await client.PostAsJsonAsync("/api/poi", invalid);
        using var updated = await client.PutAsJsonAsync("/api/poi/1", invalid);

        Assert.Equal(HttpStatusCode.BadRequest, created.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, updated.StatusCode);
        Assert.Equal(before, await client.GetStringAsync("/api/poi"));
    }

    private static object Poi(string name, double latitude = 10.7, double longitude = 106.7, double radiusMeters = 30)
        => new { name, description = "Description", latitude, longitude, radiusMeters };
}
