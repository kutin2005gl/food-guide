using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using WebAPI.Models.Entities;
using Xunit;

namespace WebAPI.Tests;

public sealed class AnalyticsTests
{
    private const string Route = "/api/analytics";

    [Fact]
    public async Task GuestEventsAreNormalizedAndDriveListenReports()
    {
        await using var factory = new ApiFactory();
        using var guest = factory.CreateClient();
        using var admin = factory.CreateClient();
        await factory.AuthenticateAsAdminAsync(admin);
        guest.DefaultRequestHeaders.Add("X-Guest-Session-Id", " test-visitor ");

        foreach (var duration in new[] { 12, 24 })
        {
            using var listen = await guest.PostAsJsonAsync($"{Route}/event",
                new { eventType = " AUDIO_PLAY ", poiId = 1, durationSeconds = duration });
            Assert.Equal(HttpStatusCode.OK, listen.StatusCode);
            Assert.Equal("poi_listen", (await listen.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("eventType").GetString());
        }

        using var qrScan = await guest.PostAsJsonAsync($"{Route}/event", new { eventType = "scan_qr", poiId = 1 });
        Assert.Equal(HttpStatusCode.OK, qrScan.StatusCode);

        var summary = await admin.GetFromJsonAsync<JsonElement>($"{Route}/summary");
        Assert.Equal(1, summary.GetProperty("total").GetInt32());
        Assert.Equal(2, summary.GetProperty("totalListens").GetInt32());
        Assert.Equal(1, summary.GetProperty("qrScans").GetInt32());
        Assert.Equal(0, summary.GetProperty("appOpens").GetInt32());

        var poi = await admin.GetFromJsonAsync<JsonElement>("/api/poi/1");
        var top = Assert.Single((await admin.GetFromJsonAsync<JsonElement[]>($"{Route}/top-pois"))!);
        Assert.Equal(1, top.GetProperty("poiId").GetInt32());
        Assert.Equal(poi.GetProperty("name").GetString(), top.GetProperty("poiName").GetString());
        Assert.Equal(2, top.GetProperty("count").GetInt32());

        var average = Assert.Single((await admin.GetFromJsonAsync<JsonElement[]>($"{Route}/avg-duration"))!);
        Assert.Equal(1, average.GetProperty("poiId").GetInt32());
        Assert.Equal(18, average.GetProperty("avgSeconds").GetInt32());

        var events = (await admin.GetFromJsonAsync<JsonElement[]>($"{Route}/events"))!;
        Assert.Equal(3, events.Length);
        Assert.All(events, item => Assert.Equal("test-visitor", item.GetProperty("sessionId").GetString()));
        Assert.Equal(new[] { 12, 24 }, events.Where(item => item.GetProperty("eventType").GetString() == "poi_listen")
            .Select(item => item.GetProperty("durationSeconds").GetInt32()).Order());

        var trend = (await admin.GetFromJsonAsync<JsonElement[]>($"{Route}/trend?days=31"))!;
        Assert.Equal(31, trend.Length);
        Assert.Equal(2, trend.Sum(day => day.GetProperty("poiListens").GetInt32()));
        Assert.Equal(1, trend.Sum(day => day.GetProperty("qrScans").GetInt32()));
    }

    [Fact]
    public async Task ActiveUsersExcludeOldSessions()
    {
        await using var factory = new ApiFactory();
        using var admin = factory.CreateClient();
        await factory.AuthenticateAsAdminAsync(admin);
        using var database = factory.OpenDatabaseContext();
        database.AnalyticsEvents.Add(new AnalyticsEvent
        {
            SessionId = "old-visitor", EventType = "app_open", CreatedAt = DateTime.UnixEpoch
        });
        await database.SaveChangesAsync();

        var result = await admin.GetFromJsonAsync<JsonElement>($"{Route}/active-users");
        Assert.Equal(0, result.GetProperty("activeUsers").GetInt32());
        Assert.Equal(5, result.GetProperty("activeWindowMinutes").GetInt32());
    }

    [Fact]
    public async Task HeatmapGroupsNearbyPointsAndRoutesGroupPointsBySession()
    {
        await using var factory = new ApiFactory();
        using var guest = factory.CreateClient();
        using var admin = factory.CreateClient();
        await factory.AuthenticateAsAdminAsync(admin);

        foreach (var (session, latitude) in new[] { ("visitor-1", 10.12341), ("visitor-2", 10.12342) })
        {
            using var location = await guest.PostAsJsonAsync($"{Route}/event",
                new { guestSessionId = session, eventType = "location", latitude, longitude = 106.45678 });
            Assert.Equal(HttpStatusCode.OK, location.StatusCode);
        }

        var point = Assert.Single((await admin.GetFromJsonAsync<JsonElement[]>($"{Route}/heatmap"))!);
        Assert.Equal(10.1234, point.GetProperty("latitude").GetDouble());
        Assert.Equal(106.4568, point.GetProperty("longitude").GetDouble());
        Assert.Equal(2, point.GetProperty("count").GetInt32());

        var routes = (await admin.GetFromJsonAsync<JsonElement[]>($"{Route}/routes"))!;
        var pointsBySession = routes.ToDictionary(route => route.GetProperty("sessionId").GetString()!,
            route => Assert.Single(route.GetProperty("points").EnumerateArray()));
        Assert.Equal(2, pointsBySession.Count);
        Assert.Equal(10.12341, pointsBySession["visitor-1"].GetProperty("latitude").GetDouble());
        Assert.Equal(10.12342, pointsBySession["visitor-2"].GetProperty("latitude").GetDouble());
    }

    [Theory]
    [InlineData("unknown_event", 10.0, 106.0)]
    [InlineData("location_update", 91.0, 106.0)]
    [InlineData("location_update", 10.0, null)]
    public async Task InvalidEventsAreRejectedWithoutBeingStored(string eventType, double latitude, double? longitude)
    {
        await using var factory = new ApiFactory();
        using var guest = factory.CreateClient();
        using var response = await guest.PostAsJsonAsync($"{Route}/event", new { eventType, latitude, longitude });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        using var database = factory.OpenDatabaseContext();
        Assert.Empty(database.AnalyticsEvents);
    }
}
