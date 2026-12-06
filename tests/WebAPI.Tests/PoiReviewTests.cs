using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using WebAPI.Models.Entities;
using Xunit;

namespace WebAPI.Tests;

public sealed class PoiReviewTests
{
    [Fact]
    public async Task VisitorsCannotUseUnverifiedPoiFromAnyPublicRoute()
    {
        await using var factory = new ApiFactory();
        using var speech = new SpeechTestHandler();
        await using var host = factory.WithSpeechProvider(speech);
        using var visitor = host.CreateClient();
        int id;
        int tourId;
        await using (var db = factory.OpenDatabaseContext())
        {
            var hidden = new Poi
            {
                Name = "Chợ chờ duyệt",
                IsVerified = false,
                Translations = [new Translation { Language = "vi", Text = "Nội dung chưa duyệt" }]
            };
            var tour = new Tour
            {
                Name = "Tour có địa điểm chưa duyệt",
                TourPois =
                [
                    new TourPoi { Order = 1, PoiId = 1 },
                    new TourPoi { Order = 2, Poi = hidden },
                    new TourPoi { Order = 3, PoiId = 2 }
                ]
            };
            db.Tours.Add(tour);
            await db.SaveChangesAsync();
            id = hidden.Id;
            tourId = tour.Id;
        }

        var images = Directory.CreateDirectory(Path.Combine(factory.TemporaryWebRoot, "images", "pois"));
        await File.WriteAllBytesAsync(Path.Combine(images.FullName, $"poi_{id}.png"), [0x89, 0x50, 0x4e, 0x47]);
        var audio = Directory.CreateDirectory(Path.Combine(factory.TemporaryWebRoot, "audio"));
        await File.WriteAllBytesAsync(Path.Combine(audio.FullName, $"tts_{id}_vi.mp3"), SpeechTestHandler.Mp3);
        var pois = (await visitor.GetFromJsonAsync<JsonElement[]>("/api/Poi"))!;
        Assert.Contains(pois, poi => poi.GetProperty("id").GetInt32() == 1);
        Assert.DoesNotContain(pois, poi => poi.GetProperty("id").GetInt32() == id);

        var tours = (await visitor.GetFromJsonAsync<JsonElement[]>("/api/Tour"))!;
        var stops = Assert.Single(tours, tour => tour.GetProperty("id").GetInt32() == tourId)
            .GetProperty("pois").EnumerateArray().Select(stop => stop.GetProperty("poiId").GetInt32());
        Assert.Equal(new[] { 1, 2 }, stops);

        foreach (var path in new[]
        {
            $"/api/Poi/{id}", $"/p/{id}", $"/api/Qr/{id}", $"/api/Qr/{id}/metadata",
            $"/api/Qr/{id}/deep-link", $"/api/Audio/{id}/vi", $"/images/pois/poi_{id}.png", $"/audio/tts_{id}_vi.mp3"
        })
        {
            using var response = await visitor.GetAsync(path);
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }
        Assert.Equal(0, speech.Calls);
        Assert.Empty((await visitor.GetFromJsonAsync<JsonElement[]>($"/api/Translation/{id}"))!);

        using var analytics = await visitor.PostAsJsonAsync("/api/Analytics/event", new { eventType = "poi_listen", poiId = id });
        using var usage = await visitor.PostAsJsonAsync("/api/Usage/events", new { eventType = "qr_scan", eventValue = id.ToString() });
        Assert.True((await analytics.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("skipped").GetBoolean());
        Assert.True((await usage.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("skipped").GetBoolean());
        await using var final = factory.OpenDatabaseContext();
        Assert.False(await final.AnalyticsEvents.AnyAsync());
        Assert.False(await final.AppUsageEvents.AnyAsync());
        await final.Pois.Where(poi => poi.Id == id).ExecuteUpdateAsync(setters => setters.SetProperty(p => p.IsVerified, true));
        using var publicImage = await visitor.GetAsync($"/images/pois/poi_{id}.png");
        using var publicAudio = await visitor.GetAsync($"/audio/tts_{id}_vi.mp3");
        Assert.Equal(HttpStatusCode.OK, publicImage.StatusCode);
        Assert.Equal(HttpStatusCode.OK, publicAudio.StatusCode);
    }

    [Fact]
    public async Task PoiListExposesRegionFieldsAndReviewStatus()
    {
        await using var factory = new ApiFactory();
        using var admin = factory.CreateClient();
        using var visitor = factory.CreateClient();
        await factory.AuthenticateAsAdminAsync(admin);
        var pending = await AddPoiAsync(factory, "Thành phố Cần Thơ");

        var adminList = (await admin.GetFromJsonAsync<JsonElement[]>("/api/Poi"))!;
        var row = Assert.Single(adminList, poi => poi.GetProperty("id").GetInt32() == pending);
        Assert.Equal("Thành phố Cần Thơ", row.GetProperty("province").GetString());
        Assert.Equal("cho", row.GetProperty("category").GetString());
        Assert.Equal("Đường Mẫu", row.GetProperty("address").GetString());
        Assert.Equal("17:00", row.GetProperty("openingHours").GetString());
        Assert.False(row.GetProperty("isVerified").GetBoolean());

        var seeded = Assert.Single(adminList, poi => poi.GetProperty("id").GetInt32() == 1);
        Assert.True(seeded.GetProperty("isVerified").GetBoolean());

        var visitorList = (await visitor.GetFromJsonAsync<JsonElement[]>("/api/Poi"))!;
        Assert.DoesNotContain(visitorList, poi => poi.GetProperty("id").GetInt32() == pending);
        Assert.All(visitorList, poi => Assert.True(poi.GetProperty("isVerified").GetBoolean()));
    }

    [Fact]
    public async Task AdminCanReviewCorrectVerifyAndRejectPoi()
    {
        await using var factory = new ApiFactory();
        using var admin = factory.CreateClient();
        using var visitor = factory.CreateClient();
        await factory.AuthenticateAsAdminAsync(admin);
        var pending = await AddPoiAsync(factory, "Hà Nội");
        var rejected = await AddPoiAsync(factory, "Hà Nội");
        var otherProvince = await AddPoiAsync(factory, "Huế");

        var initial = (await admin.GetFromJsonAsync<JsonElement[]>("/api/Poi/review"))!;
        Assert.Equal(3, initial.Length);
        var row = Assert.Single(initial, poi => poi.GetProperty("id").GetInt32() == pending);
        Assert.Equal("Hà Nội", row.GetProperty("province").GetString());
        Assert.Equal("cho", row.GetProperty("category").GetString());
        Assert.Equal("Đường Mẫu", row.GetProperty("address").GetString());
        Assert.Equal("17:00", row.GetProperty("openingHours").GetString());
        Assert.Equal("ai-research-51", row.GetProperty("dataSource").GetString());
        Assert.StartsWith("fixture:", row.GetProperty("externalKey").GetString());
        Assert.Equal("[\"https://example.org\"]", row.GetProperty("sourceUrls").GetString());
        Assert.Equal("[\"Cần kiểm tra\"]", row.GetProperty("warnings").GetString());
        Assert.Equal(JsonValueKind.Null, row.GetProperty("verifiedAt").ValueKind);
        Assert.Equal(JsonValueKind.Null, row.GetProperty("verifiedBy").ValueKind);

        using var reject = await admin.PostAsync($"/api/Poi/{rejected}/reject", null);
        Assert.Equal(HttpStatusCode.NoContent, reject.StatusCode);
        var filtered = $"/api/Poi/review?province={Uri.EscapeDataString("Hà Nội")}&status=";
        var waiting = Assert.Single((await admin.GetFromJsonAsync<JsonElement[]>(filtered + "pending"))!);
        Assert.Equal(pending, waiting.GetProperty("id").GetInt32());
        var declined = Assert.Single((await admin.GetFromJsonAsync<JsonElement[]>(filtered + "rejected"))!);
        Assert.Equal(rejected, declined.GetProperty("id").GetInt32());
        Assert.False(declined.GetProperty("isActive").GetBoolean());
        Assert.False(declined.GetProperty("isVerified").GetBoolean());

        using var invalid = await admin.PostAsJsonAsync($"/api/Poi/{pending}/verify", new { latitude = 91 });
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        using var verified = await admin.PostAsJsonAsync($"/api/Poi/{pending}/verify", new
        {
            latitude = 21.2, longitude = 105.8, radiusMeters = 75
        });
        Assert.Equal(HttpStatusCode.NoContent, verified.StatusCode);
        using var verifiedWithoutCorrections = await admin.PostAsync($"/api/Poi/{otherProvince}/verify", null);
        Assert.Equal(HttpStatusCode.NoContent, verifiedWithoutCorrections.StatusCode);
        using var rejectVerified = await admin.PostAsync($"/api/Poi/{pending}/reject", null);
        Assert.Equal(HttpStatusCode.NotFound, rejectVerified.StatusCode);

        await using var db = factory.OpenDatabaseContext();
        var poi = (await db.Pois.FindAsync(pending))!;
        Assert.True(poi.IsVerified);
        Assert.True(poi.IsActive);
        Assert.Equal("test-admin", poi.VerifiedBy);
        Assert.InRange(poi.VerifiedAt!.Value, DateTime.UtcNow.AddMinutes(-1), DateTime.UtcNow);
        Assert.Equal((21.2, 105.8, 75d), (poi.Latitude, poi.Longitude, poi.RadiusMeters));
        var unchanged = (await db.Pois.FindAsync(otherProvince))!;
        Assert.Equal((21d, 105d, 60d), (unchanged.Latitude, unchanged.Longitude, unchanged.RadiusMeters));
        var remaining = Assert.Single((await admin.GetFromJsonAsync<JsonElement[]>("/api/Poi/review"))!);
        Assert.Equal(rejected, remaining.GetProperty("id").GetInt32());
        using var visible = await visitor.GetAsync($"/api/Poi/{pending}");
        using var hidden = await visitor.GetAsync($"/api/Poi/{rejected}");
        Assert.Equal(HttpStatusCode.OK, visible.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, hidden.StatusCode);

        using var created = await admin.PostAsJsonAsync("/api/Poi", new
        {
            name = "Địa điểm do quản trị viên tạo",
            description = "Mô tả",
            latitude = 21,
            longitude = 105,
            radiusMeters = 30
        });
        created.EnsureSuccessStatusCode();
        Assert.True((await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("isVerified").GetBoolean());
    }

    [Fact]
    public async Task StaffCanReadPendingPoiButReviewRoutesAreAdminOnly()
    {
        await using var factory = new ApiFactory();
        using var staff = factory.CreateClient();
        using var visitor = factory.CreateClient();
        var id = await AddPoiAsync(factory, "Hà Nội");
        await using (var db = factory.OpenDatabaseContext())
        {
            db.AdminUsers.Add(new AdminUser
            {
                Username = "review-staff",
                FullName = "Nhân viên",
                Role = "Staff",
                PoiId = id,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("Staff-test-password")
            });
            await db.SaveChangesAsync();
        }
        using var login = await staff.PostAsJsonAsync("/api/Auth/login",
            new { username = "review-staff", password = "Staff-test-password" });
        login.EnsureSuccessStatusCode();
        staff.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            (await login.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("token").GetString());

        var pois = (await staff.GetFromJsonAsync<JsonElement[]>("/api/Poi"))!;
        Assert.Contains(pois, poi => poi.GetProperty("id").GetInt32() == id);
        using var detail = await staff.GetAsync($"/api/Poi/{id}");
        Assert.Equal(HttpStatusCode.OK, detail.StatusCode);

        foreach (var (method, path) in new[]
        {
            (HttpMethod.Get, "/api/Poi/review"),
            (HttpMethod.Post, $"/api/Poi/{id}/verify"),
            (HttpMethod.Post, $"/api/Poi/{id}/reject")
        })
        {
            using var staffRequest = new HttpRequestMessage(method, path);
            using var staffResponse = await staff.SendAsync(staffRequest);
            Assert.Equal(HttpStatusCode.Forbidden, staffResponse.StatusCode);
            using var visitorRequest = new HttpRequestMessage(method, path);
            using var visitorResponse = await visitor.SendAsync(visitorRequest);
            Assert.Equal(HttpStatusCode.Unauthorized, visitorResponse.StatusCode);
        }
    }

    private static async Task<int> AddPoiAsync(ApiFactory factory, string province)
    {
        await using var db = factory.OpenDatabaseContext();
        var poi = new Poi
        {
            Name = "Chợ chờ duyệt",
            Latitude = 21,
            Longitude = 105,
            RadiusMeters = 60,
            Province = province,
            Category = "cho",
            Address = "Đường Mẫu",
            OpeningHours = "17:00",
            SourceUrls = "[\"https://example.org\"]",
            Warnings = "[\"Cần kiểm tra\"]",
            DataSource = "ai-research-51",
            ExternalKey = $"fixture:{Guid.NewGuid():N}",
            IsVerified = false
        };
        db.Pois.Add(poi);
        await db.SaveChangesAsync();
        return poi.Id;
    }
}
