using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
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
