using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using WebAPI.Models.Entities;
using Xunit;

namespace WebAPI.Tests;

public sealed class AudioStatusTests
{
    private const string StaffPassword = "Staff-test-password";

    [Fact]
    public async Task StatusReportsCachedAndNotCachedWithoutCallingTheProvider()
    {
        using var handler = new SpeechTestHandler();
        await using var factory = new ApiFactory();
        await using var host = factory.WithSpeechProvider(handler);
        using var client = host.CreateClient();
        await factory.AuthenticateAsAdminAsync(client);

        Assert.Equal("notCached", await StateAsync(client, 1, "vi"));
        Assert.Equal(0, handler.Calls);
        Assert.False(Directory.Exists(factory.AudioCacheDirectory));

        // Generating through the public endpoint creates the cache file; status then sees it.
        using var anonymous = host.CreateClient();
        Assert.Equal(SpeechTestHandler.Mp3, await anonymous.GetByteArrayAsync("/api/audio/1/vi"));
        Assert.Equal(1, handler.Calls);
        Assert.Equal("cached", await StateAsync(client, 1, "vi"));

        // A changed text has a different key, so it is not cached again.
        await using (var db = factory.OpenDatabaseContext())
        {
            var translation = await db.Translations.SingleAsync(t => t.PoiId == 1 && t.Language == "vi");
            translation.Text = "Nội dung đã sửa.";
            await db.SaveChangesAsync();
        }

        Assert.Equal("notCached", await StateAsync(client, 1, "vi"));
        Assert.Equal(1, handler.Calls);
        Assert.Single(Directory.GetFiles(factory.AudioCacheDirectory));
    }

    [Fact]
    public async Task StatusSeesAPreExistingCacheFile()
    {
        using var handler = new SpeechTestHandler();
        await using var factory = new ApiFactory();
        await using var host = factory.WithSpeechProvider(handler);
        using var client = host.CreateClient();
        await factory.AuthenticateAsAdminAsync(client);

        // Warm the cache, then hide and restore the file: status follows the file on disk.
        using var anonymous = host.CreateClient();
        await anonymous.GetByteArrayAsync("/api/audio/1/vi");
        var file = Assert.Single(Directory.GetFiles(factory.AudioCacheDirectory));
        File.Move(file, file + ".bak");
        Assert.Equal("notCached", await StateAsync(client, 1, "vi"));
        File.Move(file + ".bak", file);
        Assert.Equal("cached", await StateAsync(client, 1, "vi"));
        Assert.Equal(1, handler.Calls);
    }

    [Fact]
    public async Task StatusIsNotConfiguredWithoutAProviderKeyAndSkipsEmptyTexts()
    {
        using var handler = new SpeechTestHandler();
        await using var factory = new ApiFactory();
        await using var host = factory.WithSpeechProvider(handler, subscriptionKey: null);
        using var client = host.CreateClient();
        await factory.AuthenticateAsAdminAsync(client);

        Assert.Equal("notConfigured", await StateAsync(client, 1, "vi"));
        using var rows = await StatusAsync(client, "1,2,9999");
        Assert.DoesNotContain(rows.RootElement.EnumerateArray(), r => r.GetProperty("poiId").GetInt32() == 9999);
        Assert.Equal(0, handler.Calls);
    }

    [Fact]
    public async Task StatusRequiresADashboardLoginAndValidatesInput()
    {
        using var handler = new SpeechTestHandler();
        await using var factory = new ApiFactory();
        await using var host = factory.WithSpeechProvider(handler);
        using var client = host.CreateClient();

        using var anonymous = await client.GetAsync("/api/audio/status?poiIds=1");
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);

        await factory.AuthenticateAsAdminAsync(client);
        using var invalid = await client.GetAsync("/api/audio/status?poiIds=abc");
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        using var empty = await StatusAsync(client, "");
        Assert.Equal(0, empty.RootElement.GetArrayLength());
        Assert.Equal(0, handler.Calls);
    }

    [Fact]
    public async Task StaffOnlySeesPoisInTheirScope()
    {
        using var handler = new SpeechTestHandler();
        await using var factory = new ApiFactory();
        await using var host = factory.WithSpeechProvider(handler);
        using var anonymous = host.CreateClient();

        int areaA, shopA, areaB;
        await using (var db = factory.OpenDatabaseContext())
        {
            var a = new Poi { Name = "Khu A", Category = "street", Province = "Đà Nẵng" };
            var b = new Poi { Name = "Khu B", Category = "street", Province = "Đà Nẵng" };
            db.Pois.AddRange(a, b);
            await db.SaveChangesAsync();
            var shop = new Poi { Name = "Quán A1", Province = "Đà Nẵng", ParentPoiId = a.Id };
            db.Pois.Add(shop);
            await db.SaveChangesAsync();
            foreach (var id in new[] { a.Id, shop.Id, b.Id })
                db.Translations.Add(new Translation { PoiId = id, Language = "vi", Text = $"Bài {id}" });
            db.AdminUsers.Add(new AdminUser
            {
                Username = "staff-area-a", FullName = "Staff A", Role = "Staff", PoiId = a.Id,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(StaffPassword), CreatedAt = DateTime.UtcNow
            });
            await db.SaveChangesAsync();
            (areaA, shopA, areaB) = (a.Id, shop.Id, b.Id);
        }

        using var login = await anonymous.PostAsJsonAsync("/api/Auth/login", new { username = "staff-area-a", password = StaffPassword });
        login.EnsureSuccessStatusCode();
        anonymous.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            (await login.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("token").GetString());

        using var rows = await StatusAsync(anonymous, $"{areaA},{shopA},{areaB}");
        var ids = rows.RootElement.EnumerateArray().Select(r => r.GetProperty("poiId").GetInt32()).Order().ToArray();
        Assert.Equal(new[] { areaA, shopA }.Order().ToArray(), ids);
        Assert.Equal(0, handler.Calls);
    }

    private static async Task<JsonDocument> StatusAsync(HttpClient client, string poiIds)
    {
        using var response = await client.GetAsync($"/api/audio/status?poiIds={poiIds}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return JsonDocument.Parse(await response.Content.ReadAsStringAsync());
    }

    private static async Task<string> StateAsync(HttpClient client, int poiId, string language)
    {
        using var rows = await StatusAsync(client, poiId.ToString());
        var row = Assert.Single(rows.RootElement.EnumerateArray(), r => r.GetProperty("language").GetString() == language);
        Assert.Equal(poiId, row.GetProperty("poiId").GetInt32());
        return row.GetProperty("state").GetString()!;
    }
}
