using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace WebAPI.Tests;

public sealed class UsageTests
{
    [Fact]
    public async Task SummaryCountsGuestEventsAndDistinctSessions()
    {
        await using var factory = new ApiFactory();
        using var guest = factory.CreateClient();
        using var admin = factory.CreateClient();
        await factory.AuthenticateAsAdminAsync(admin);
        guest.DefaultRequestHeaders.Add("X-Guest-Session-Id", " usage-visitor ");

        using var invalidEvent = await guest.PostAsJsonAsync("/api/usage/events", new { eventType = " " });
        Assert.Equal(HttpStatusCode.BadRequest, invalidEvent.StatusCode);
        foreach (var eventType in new[] { " APP_OPEN ", "QR_SCAN" })
        {
            using var response = await guest.PostAsJsonAsync("/api/usage/events", new { eventType });
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var recorded = await response.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal("usage-visitor", recorded.GetProperty("guestSessionId").GetString());
        }

        var summary = await admin.GetFromJsonAsync<JsonElement>("/api/usage/summary?days=100");
        Assert.Equal(90, summary.GetProperty("range").GetProperty("days").GetInt32());
        var totals = summary.GetProperty("totals");
        Assert.Equal(1, totals.GetProperty("uniqueUsers").GetInt32());
        Assert.Equal(1, totals.GetProperty("qrScans").GetInt32());
        Assert.Equal(1, totals.GetProperty("appOpens").GetInt32());
        Assert.Equal(2, totals.GetProperty("totalEvents").GetInt32());
        Assert.Equal(2, summary.GetProperty("perDay").EnumerateArray().Sum(day => day.GetProperty("totalEvents").GetInt32()));
    }
}
