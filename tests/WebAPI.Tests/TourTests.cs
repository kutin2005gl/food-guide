using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace WebAPI.Tests;

public sealed class TourTests
{
    private const string Route = "/api/tour";
    private const int MissingId = int.MaxValue;

    [Fact]
    public async Task PublicToursReturnStopsInOrderAndHideDeletedTours()
    {
        await using var factory = new ApiFactory();
        using var publicClient = factory.CreateClient();
        using var admin = factory.CreateClient();
        await factory.AuthenticateAsAdminAsync(admin);

        var tour = Assert.Single(await publicClient.GetFromJsonAsync<JsonElement[]>(Route) ?? []);
        var id = tour.GetProperty("id").GetInt32();
        var stops = tour.GetProperty("pois").EnumerateArray().ToArray();
        Assert.Equal(7, stops.Length);
        Assert.Equal(Enumerable.Range(1, stops.Length), stops.Select(stop => stop.GetProperty("order").GetInt32()));
        Assert.Equal(stops.Length, stops.Select(stop => stop.GetProperty("poiId").GetInt32()).Distinct().Count());
        Assert.All(stops, stop => Assert.False(string.IsNullOrWhiteSpace(stop.GetProperty("name").GetString())));

        using var deleted = await admin.DeleteAsync($"{Route}/{id}");
        Assert.Equal(HttpStatusCode.OK, deleted.StatusCode);
        Assert.Empty((await publicClient.GetFromJsonAsync<JsonElement[]>(Route))!);

        using var database = factory.OpenDatabaseContext();
        Assert.False((await database.Tours.FindAsync(id))!.IsActive);
    }

    [Fact]
    public async Task TourWritesRejectInvalidBodiesAndMissingIds()
    {
        await using var factory = new ApiFactory();
        using var admin = factory.CreateClient();
        await factory.AuthenticateAsAdminAsync(admin);

        using var invalidCreate = await admin.PostAsJsonAsync(Route, new { description = "", poiIds = new[] { 1 } });
        Assert.Equal(HttpStatusCode.BadRequest, invalidCreate.StatusCode);
        var valid = new { name = "Tasting tour", description = "", poiIds = new[] { 1 } };
        var invalidUpdates = new[]
        {
            new { name = " ", valid.description, valid.poiIds },
            new { valid.name, valid.description, poiIds = Array.Empty<int>() }
        };
        foreach (var body in invalidUpdates)
        {
            using var invalid = await admin.PutAsJsonAsync($"{Route}/1", body);
            Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        }

        using var missingUpdate = await admin.PutAsJsonAsync($"{Route}/{MissingId}", valid);
        using var missingDelete = await admin.DeleteAsync($"{Route}/{MissingId}");
        Assert.Equal(HttpStatusCode.NotFound, missingUpdate.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, missingDelete.StatusCode);
    }
}
