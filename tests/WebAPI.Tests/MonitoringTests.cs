using System.Net.Http.Json;
using System.Text.Json;
using WebAPI.Controllers;
using WebAPI.Models.Entities;
using Xunit;

namespace WebAPI.Tests;

public sealed class MonitoringTests
{
    [Fact]
    public async Task WeeklyGroupsBothEventSourcesIntoSevenUtcDays()
    {
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        await factory.AuthenticateAsAdminAsync(client);

        var today = DateTime.UtcNow.Date;
        var dates = Enumerable.Range(-7, 15).Select(offset => today.AddDays(offset)).ToArray();
        using var database = factory.OpenDatabaseContext();
        foreach (var date in dates)
        {
            database.AppUsageEvents.Add(new AppUsageEvent
            {
                GuestSessionId = "visitor", EventType = "scan_qr", CreatedAtUtc = date
            });
            database.AnalyticsEvents.Add(new AnalyticsEvent
            {
                SessionId = "VISITOR", EventType = "audio_play", CreatedAt = date
            });
        }
        await database.SaveChangesAsync();

        var weekly = await client.GetFromJsonAsync<MonitoringWeeklyDto>("/api/monitoring/weekly");
        Assert.NotNull(weekly);
        Assert.Equal(DayOfWeek.Monday, weekly.WeekStart.DayOfWeek);
        Assert.Equal(weekly.WeekStart.AddDays(6), weekly.WeekEnd);
        Assert.Equal(Enumerable.Range(1, 7), weekly.Days.Select(day => day.DayOfWeek));
        Assert.Equal(dates.Where(date => date >= weekly.WeekStart && date <= weekly.WeekEnd),
            weekly.Days.Select(day => day.Date));
        Assert.All(weekly.Days, day =>
        {
            Assert.Equal(1, day.UniqueDevices);
            Assert.Equal(1, day.QrScans);
            Assert.Equal(1, day.PoiListens);
            Assert.Equal(0, day.AppOpens);
            Assert.Equal(2, day.TotalEvents);
        });
    }

    [Fact]
    public async Task SummaryCountsOneEventPerQrScanAndIgnoresLegacyIncrements()
    {
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        await factory.AuthenticateAsAdminAsync(client);

        // Old app versions wrote two extra "qr_monitoring_increment" rows for every scan.
        foreach (var eventType in new[] { "qr_scan", "qr_monitoring_increment", "qr_monitoring_increment" })
        {
            using var response = await client.PostAsJsonAsync("/api/usage/events", new { eventType, eventValue = "1" });
            response.EnsureSuccessStatusCode();
        }

        var summary = await client.GetFromJsonAsync<JsonElement>("/api/monitoring/summary");

        Assert.Equal(1, summary.GetProperty("totalQrScans").GetInt32());
        Assert.Equal(1, summary.GetProperty("totalEvents").GetInt32());
    }
}
