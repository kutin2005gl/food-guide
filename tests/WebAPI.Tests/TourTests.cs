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
    public async Task AdminCanCreateAndReorderTourWithOrderedResponses()
    {
        await using var factory = new ApiFactory();
        using var publicClient = factory.CreateClient();
        using var admin = factory.CreateClient();
        await factory.AuthenticateAsAdminAsync(admin);

        var seededTour = Assert.Single((await publicClient.GetFromJsonAsync<JsonElement[]>(Route))!);
        var stops = seededTour.GetProperty("pois").EnumerateArray().Take(2).Select(stop => new
        {
            poiId = stop.GetProperty("poiId").GetInt32(),
            name = stop.GetProperty("name").GetString()
        }).ToArray();
        Assert.Equal(2, stops.Length);

        var initial = new { name = "Tasting tour", description = "Two stops", poiIds = new[] { stops[0].poiId, stops[1].poiId } };
        using var created = await admin.PostAsJsonAsync(Route, initial);
        Assert.Contains(created.StatusCode, new[] { HttpStatusCode.OK, HttpStatusCode.Created });
        var createdTour = await created.Content.ReadFromJsonAsync<JsonElement>();
        var id = createdTour.GetProperty("id").GetInt32();
        Assert.NotEqual(seededTour.GetProperty("id").GetInt32(), id);
        var expected = new
        {
            id,
            initial.name,
            initial.description,
            isActive = true,
            pois = stops.Select((stop, index) => new { order = index + 1, stop.poiId, stop.name }).ToArray()
        };
        Assert.True(JsonElement.DeepEquals(JsonSerializer.SerializeToElement(expected), createdTour), createdTour.GetRawText());

        var reordered = new { name = "Evening tasting tour", description = "Reversed stops", poiIds = new[] { stops[1].poiId, stops[0].poiId } };
        using var updated = await admin.PutAsJsonAsync($"{Route}/{id}", reordered);
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        var updatedTour = await updated.Content.ReadFromJsonAsync<JsonElement>();
        var expectedUpdate = expected with
        {
            name = reordered.name,
            description = reordered.description,
            pois = stops.Reverse().Select((stop, index) => new { order = index + 1, stop.poiId, stop.name }).ToArray()
        };
        Assert.True(JsonElement.DeepEquals(JsonSerializer.SerializeToElement(expectedUpdate), updatedTour), updatedTour.GetRawText());

        var tours = await publicClient.GetFromJsonAsync<JsonElement[]>(Route);
        var readTour = Assert.Single(tours!, tour => tour.GetProperty("id").GetInt32() == id);
        Assert.True(JsonElement.DeepEquals(updatedTour, readTour), readTour.GetRawText());
    }

    [Theory]
    [InlineData(" ", 2)]
    [InlineData("Tasting tour", MissingId)]
    public async Task TourWritesRejectBlankNamesAndUnknownPoisWithoutSaving(string name, int secondPoiId)
    {
        await using var factory = new ApiFactory();
        using var admin = factory.CreateClient();
        await factory.AuthenticateAsAdminAsync(admin);

        var before = await admin.GetStringAsync(Route);
        var body = new { name, description = "Invalid tour", poiIds = new[] { 1, secondPoiId } };
        using var created = await admin.PostAsJsonAsync(Route, body);
        Assert.Equal(HttpStatusCode.BadRequest, created.StatusCode);

        using var updated = await admin.PutAsJsonAsync($"{Route}/1", body);
        Assert.Equal(HttpStatusCode.BadRequest, updated.StatusCode);
        Assert.Equal(before, await admin.GetStringAsync(Route));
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
