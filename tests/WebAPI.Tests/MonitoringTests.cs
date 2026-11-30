using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using WebAPI.Data;
using WebAPI.Models.Entities;
using Xunit;

namespace WebAPI.Tests;

public sealed class MonitoringTests
{
    [Fact]
    public async Task SummaryCountsOneEventPerQrScanAndIgnoresLegacyIncrements()
    {
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        await AuthenticateAsAdminAsync(factory, client);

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

    private static async Task AuthenticateAsAdminAsync(ApiFactory factory, HttpClient client)
    {
        const string password = "Monitoring-test-password-1";
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.AdminUsers.Add(new AdminUser
            {
                Username = "monitoring-admin",
                FullName = "Monitoring admin",
                Role = "Admin",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(password),
                CreatedAt = DateTime.UtcNow
            });
            await db.SaveChangesAsync();
        }

        using var login = await client.PostAsJsonAsync("/api/auth/login", new { username = "monitoring-admin", password });
        login.EnsureSuccessStatusCode();
        var token = (await login.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("token").GetString();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
    }
}
