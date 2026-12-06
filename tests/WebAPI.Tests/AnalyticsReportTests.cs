using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using WebAPI.Data;
using WebAPI.Models.Entities;
using Xunit;

namespace WebAPI.Tests;

public sealed class AnalyticsReportTests
{
    private const string Route = "/api/analytics";
    private const string Province = "Tỉnh thử nghiệm";

    private sealed record Seed(int AreaId, int ShopA, int ShopB, int QuietAreaId);

    // Một khu có 2 quán + một khu thứ hai chưa ai nghe, cùng một tỉnh riêng để lọc khỏi dữ liệu mẫu.
    private static async Task<Seed> SeedAreasAsync(ApiFactory factory)
    {
        using var db = factory.OpenDatabaseContext();
        var area = new Poi { Name = "Khu A", Province = Province };
        var quiet = new Poi { Name = "Khu B", Province = Province, IsVerified = false };
        db.Pois.AddRange(area, quiet);
        await db.SaveChangesAsync();
        var shopA = new Poi { Name = "Quán A1", Province = Province, ParentPoiId = area.Id };
        var shopB = new Poi { Name = "Quán A2", Province = Province, ParentPoiId = area.Id };
        db.Pois.AddRange(shopA, shopB);
        await db.SaveChangesAsync();
        return new Seed(area.Id, shopA.Id, shopB.Id, quiet.Id);
    }

    private static async Task AddListensAsync(ApiFactory factory, params (int? PoiId, DateTime At, int? Seconds, string Session)[] events)
    {
        using var db = factory.OpenDatabaseContext();
        foreach (var e in events)
        {
            db.AnalyticsEvents.Add(new AnalyticsEvent
            {
                EventType = "poi_listen", PoiId = e.PoiId, CreatedAt = e.At, DurationSeconds = e.Seconds, SessionId = e.Session
            });
        }

        await db.SaveChangesAsync();
    }

    private static string Query(string path, string range) =>
        $"{Route}/{path}?range={range}&province={Uri.EscapeDataString(Province)}";

    [Fact]
    public async Task ShopListensRollUpIntoTheirArea()
    {
        await using var factory = new ApiFactory();
        using var admin = factory.CreateClient();
        await factory.AuthenticateAsAdminAsync(admin);
        var seed = await SeedAreasAsync(factory);
        var now = DateTime.UtcNow;
        await AddListensAsync(factory,
            (seed.ShopA, now, 60, "s1"), (seed.ShopA, now, 120, "s2"), (seed.ShopB, now, null, "s3"), (seed.AreaId, now, 30, "s4"));

        var rows = (await admin.GetFromJsonAsync<JsonElement[]>(Query("by-area", "7d")))!;
        var area = Assert.Single(rows);
        Assert.Equal(seed.AreaId, area.GetProperty("id").GetInt32());
        Assert.Equal(4, area.GetProperty("listens").GetInt32());
        Assert.Equal(70, area.GetProperty("avgSeconds").GetInt32()); // (60+120+30)/3: listen không có thời lượng không tính
        Assert.Equal(2, area.GetProperty("shopCount").GetInt32());
        var top = area.GetProperty("topShop");
        Assert.Equal(seed.ShopA, top.GetProperty("id").GetInt32());
        Assert.Equal(2, top.GetProperty("listens").GetInt32());

        var provinces = (await admin.GetFromJsonAsync<JsonElement[]>($"{Route}/by-province?range=7d"))!;
        var province = Assert.Single(provinces, p => p.GetProperty("province").GetString() == Province);
        Assert.Equal(4, province.GetProperty("listens").GetInt32());
        Assert.Equal(2, province.GetProperty("areas").GetInt32());
        Assert.Equal(2, province.GetProperty("shops").GetInt32());
    }

    [Fact]
    public async Task ProvincesWithoutListensAreStillListed()
    {
        await using var factory = new ApiFactory();
        using var admin = factory.CreateClient();
        await factory.AuthenticateAsAdminAsync(admin);
        await SeedAreasAsync(factory);

        var provinces = (await admin.GetFromJsonAsync<JsonElement[]>($"{Route}/by-province?range=30d"))!;
        var province = Assert.Single(provinces, p => p.GetProperty("province").GetString() == Province);
        Assert.Equal(0, province.GetProperty("listens").GetInt32());
        Assert.Equal(2, province.GetProperty("areas").GetInt32());
    }

    [Fact]
    public async Task RangeFiltersEventsAndOverviewReportsDeltaAgainstPreviousPeriod()
    {
        await using var factory = new ApiFactory();
        using var admin = factory.CreateClient();
        await factory.AuthenticateAsAdminAsync(admin);
        var seed = await SeedAreasAsync(factory);
        var now = DateTime.UtcNow;
        await AddListensAsync(factory,
            (seed.ShopA, now, 100, "a"), (seed.ShopA, now, 100, "b"), (seed.ShopA, now, 100, "b"), // kỳ này: 3 lượt, 2 thiết bị
            (seed.ShopA, now.AddDays(-10), 50, "c"),                                                  // kỳ trước của 7d: 1 lượt
            (seed.ShopB, now.AddDays(-20), 50, "d"));                                                 // ngoài 7d, trong 30d

        var week = await admin.GetFromJsonAsync<JsonElement>($"{Route}/overview?range=7d");
        Assert.Equal(3, week.GetProperty("listens").GetProperty("value").GetInt32());
        Assert.Equal(1, week.GetProperty("listens").GetProperty("previous").GetInt32());
        Assert.Equal(200, week.GetProperty("listens").GetProperty("changePercent").GetInt32());
        Assert.Equal("up", week.GetProperty("listens").GetProperty("direction").GetString());
        Assert.Equal(2, week.GetProperty("devices").GetProperty("value").GetInt32());
        Assert.Equal(100, week.GetProperty("avgListenSeconds").GetProperty("value").GetInt32());
        Assert.Equal(1, week.GetProperty("areasHeard").GetProperty("value").GetInt32());

        var month = await admin.GetFromJsonAsync<JsonElement>($"{Route}/overview?range=30d");
        Assert.Equal(5, month.GetProperty("listens").GetProperty("value").GetInt32());

        var all = await admin.GetFromJsonAsync<JsonElement>($"{Route}/overview?range=all");
        Assert.Equal(5, all.GetProperty("listens").GetProperty("value").GetInt32());
        Assert.Equal(JsonValueKind.Null, all.GetProperty("listens").GetProperty("previous").ValueKind);
        Assert.Equal(JsonValueKind.Null, all.GetProperty("listens").GetProperty("direction").ValueKind);

        var defaulted = await admin.GetFromJsonAsync<JsonElement>($"{Route}/overview");
        Assert.Equal("30d", defaulted.GetProperty("range").GetString());

        var weekAreas = (await admin.GetFromJsonAsync<JsonElement[]>(Query("by-area", "7d")))!;
        Assert.Equal(3, Assert.Single(weekAreas).GetProperty("listens").GetInt32());
        var monthAreas = (await admin.GetFromJsonAsync<JsonElement[]>(Query("by-area", "30d")))!;
        Assert.Equal(5, Assert.Single(monthAreas).GetProperty("listens").GetInt32());

        using var bad = await admin.GetAsync($"{Route}/overview?range=1y");
        Assert.Equal(HttpStatusCode.BadRequest, bad.StatusCode);
    }

    [Fact]
    public async Task HoursAreBucketedInVietnamTimeAndPeakWindowIsReported()
    {
        await using var factory = new ApiFactory();
        using var admin = factory.CreateClient();
        await factory.AuthenticateAsAdminAsync(admin);
        var seed = await SeedAreasAsync(factory);
        var day = DateTime.UtcNow.Date;
        // 11:30 UTC = 18:30 VN (x3); 17:10 UTC = 00:10 VN hôm sau; 13:00 UTC = 20:00 VN (x2)
        await AddListensAsync(factory,
            (seed.ShopA, day.AddHours(11.5), null, "1"), (seed.ShopA, day.AddHours(11.5), null, "2"), (seed.ShopA, day.AddHours(11.5), null, "3"),
            (seed.ShopB, day.AddHours(17).AddMinutes(10), null, "4"),
            (seed.ShopB, day.AddHours(13), null, "5"), (seed.ShopB, day.AddHours(13), null, "6"));

        var result = await admin.GetFromJsonAsync<JsonElement>(Query("by-hour", "all"));
        var hours = result.GetProperty("hours").EnumerateArray().ToArray();
        Assert.Equal(24, hours.Length);
        Assert.Equal(3, hours[18].GetProperty("listens").GetInt32());
        Assert.Equal(2, hours[20].GetProperty("listens").GetInt32());
        Assert.Equal(1, hours[0].GetProperty("listens").GetInt32());
        Assert.Equal(0, hours[11].GetProperty("listens").GetInt32()); // sẽ là 3 nếu đọc nhầm giờ UTC
        Assert.Equal(6, result.GetProperty("total").GetInt32());
        var peak = result.GetProperty("peak");
        Assert.Equal("18h–21h", peak.GetProperty("label").GetString());
        Assert.Equal(5, peak.GetProperty("listens").GetInt32());
        Assert.Equal(83, peak.GetProperty("sharePercent").GetInt32());
    }

    [Fact]
    public async Task HourChartIsEmptyWithoutListens()
    {
        await using var factory = new ApiFactory();
        using var admin = factory.CreateClient();
        await factory.AuthenticateAsAdminAsync(admin);
        await SeedAreasAsync(factory);

        var result = await admin.GetFromJsonAsync<JsonElement>(Query("by-hour", "7d"));
        Assert.Equal(0, result.GetProperty("total").GetInt32());
        Assert.Equal(JsonValueKind.Null, result.GetProperty("peak").ValueKind);
    }

    [Fact]
    public async Task UnheardAreasExplainWhy()
    {
        await using var factory = new ApiFactory();
        using var admin = factory.CreateClient();
        await factory.AuthenticateAsAdminAsync(admin);
        var seed = await SeedAreasAsync(factory);

        // Khu B: chưa duyệt, không bản dịch, không audio → 3 lý do.
        var rows = (await admin.GetFromJsonAsync<JsonElement[]>(Query("unheard", "30d")))!;
        var quiet = Assert.Single(rows, r => r.GetProperty("id").GetInt32() == seed.QuietAreaId);
        Assert.Equal(new[] { "Chưa duyệt", "Thiếu bản dịch", "Thiếu audio" },
            quiet.GetProperty("reasons").EnumerateArray().Select(r => r.GetString()).ToArray());

        // Khu A đã đủ bản dịch + audio mọi ngôn ngữ và đã duyệt → chỉ "Chưa có khách ghé".
        using (var db = factory.OpenDatabaseContext())
        {
            foreach (var code in db.SupportedLanguages.Select(l => l.Code).ToList())
            {
                db.Translations.Add(new Translation { PoiId = seed.AreaId, Language = code, Text = "x" });
                db.AudioFiles.Add(new AudioFile { PoiId = seed.AreaId, Language = code, FilePath = $"/audio/{code}.mp3" });
            }

            await db.SaveChangesAsync();
        }

        rows = (await admin.GetFromJsonAsync<JsonElement[]>(Query("unheard", "30d")))!;
        var area = Assert.Single(rows, r => r.GetProperty("id").GetInt32() == seed.AreaId);
        Assert.Equal(new[] { "Chưa có khách ghé" },
            area.GetProperty("reasons").EnumerateArray().Select(r => r.GetString()).ToArray());

        // Chỉ thiếu audio một ngôn ngữ.
        using (var db = factory.OpenDatabaseContext())
        {
            db.AudioFiles.Remove(db.AudioFiles.First(a => a.PoiId == seed.AreaId && a.Language == "fr"));
            await db.SaveChangesAsync();
        }

        rows = (await admin.GetFromJsonAsync<JsonElement[]>(Query("unheard", "30d")))!;
        area = Assert.Single(rows, r => r.GetProperty("id").GetInt32() == seed.AreaId);
        Assert.Equal(new[] { "Thiếu audio" },
            area.GetProperty("reasons").EnumerateArray().Select(r => r.GetString()).ToArray());

        // Có lượt nghe trên quán thì khu rời danh sách.
        await AddListensAsync(factory, (seed.ShopA, DateTime.UtcNow, 10, "s"));
        rows = (await admin.GetFromJsonAsync<JsonElement[]>(Query("unheard", "30d")))!;
        Assert.DoesNotContain(rows, r => r.GetProperty("id").GetInt32() == seed.AreaId);
    }

    [Theory]
    [InlineData("overview")]
    [InlineData("by-province")]
    [InlineData("by-area")]
    [InlineData("by-hour")]
    [InlineData("unheard")]
    public async Task ReportEndpointsAreAdminOnly(string path)
    {
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        using var anonymous = await client.GetAsync($"{Route}/{path}");
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);

        const string password = "Test-staff-password-1";
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.AdminUsers.Add(new AdminUser
            {
                Username = "test-staff", FullName = "Staff", Role = "Staff", PoiId = 1,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(password), CreatedAt = DateTime.UtcNow
            });
            await db.SaveChangesAsync();
        }

        using var login = await client.PostAsJsonAsync("/api/auth/login", new { username = "test-staff", password });
        login.EnsureSuccessStatusCode();
        var token = (await login.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("token").GetString();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var staff = await client.GetAsync($"{Route}/{path}");
        Assert.Equal(HttpStatusCode.Forbidden, staff.StatusCode);

        using var admin = factory.CreateClient();
        await factory.AuthenticateAsAdminAsync(admin);
        using var ok = await admin.GetAsync($"{Route}/{path}");
        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
    }
}
