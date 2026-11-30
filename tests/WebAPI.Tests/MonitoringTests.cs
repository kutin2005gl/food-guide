using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace WebAPI.Tests;

public sealed class MonitoringTests
{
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
