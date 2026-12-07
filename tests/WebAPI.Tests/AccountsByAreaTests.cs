using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using WebAPI.Models.Entities;
using Xunit;

namespace WebAPI.Tests;

public sealed class AccountsByAreaTests
{
    private const string StaffPassword = "Staff-test-password";

    private sealed record Seed(int AreaA, int ShopA1, int ShopA2, int AreaB, int ShopB1);

    private static async Task<Seed> SeedPoisAsync(ApiFactory factory)
    {
        _ = factory.Server; // khởi động host để migration tạo bảng trước khi seed
        await using var db = factory.OpenDatabaseContext();
        var areaA = new Poi { Name = "Khu A", Category = "street", Province = "Đà Nẵng" };
        var areaB = new Poi { Name = "Khu B", Category = "street", Province = "Đà Nẵng" };
        db.Pois.AddRange(areaA, areaB);
        await db.SaveChangesAsync();
        var a1 = new Poi { Name = "Quán A1", ParentPoiId = areaA.Id, Province = "Đà Nẵng" };
        var a2 = new Poi { Name = "Quán A2", ParentPoiId = areaA.Id, Province = "Đà Nẵng" };
        var b1 = new Poi { Name = "Quán B1", ParentPoiId = areaB.Id, Province = "Đà Nẵng" };
        db.Pois.AddRange(a1, a2, b1);
        await db.SaveChangesAsync();
        return new Seed(areaA.Id, a1.Id, a2.Id, areaB.Id, b1.Id);
    }

    private static async Task AddStaffAsync(ApiFactory factory, string username, int? poiId, bool isActive = true)
    {
        await using var db = factory.OpenDatabaseContext();
        db.AdminUsers.Add(new AdminUser
        {
            Username = username,
            FullName = username,
            Role = "Staff",
            PoiId = poiId,
            IsActive = isActive,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(StaffPassword),
            CreatedAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync();
    }

    private static async Task<HttpClient> LoginAsync(ApiFactory factory, string username)
    {
        var client = factory.CreateClient();
        using var login = await client.PostAsJsonAsync("/api/Auth/login", new { username, password = StaffPassword });
        login.EnsureSuccessStatusCode();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            (await login.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("token").GetString());
        return client;
    }

    private static Task<HttpResponseMessage> EditAsync(HttpClient client, int poiId, string description) =>
        client.PutAsJsonAsync($"/api/poi/{poiId}", new
        {
            name = $"Sửa {poiId}",
            description,
            latitude = 10.76,
            longitude = 106.70,
            radiusMeters = 40
        });

    private static async Task<string> MessageAsync(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("message").GetString()!;

    [Fact]
    public async Task AreaStaffManagesTheAreaAndItsShopsButNotAnotherArea()
    {
        await using var factory = new ApiFactory();
        var seed = await SeedPoisAsync(factory);
        await AddStaffAsync(factory, "area-staff", seed.AreaA);
        using var staff = await LoginAsync(factory, "area-staff");

        foreach (var id in new[] { seed.AreaA, seed.ShopA1, seed.ShopA2 })
        {
            using var ok = await EditAsync(staff, id, "Mô tả mới");
            Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        }

        foreach (var id in new[] { seed.AreaB, seed.ShopB1 })
        {
            using var denied = await EditAsync(staff, id, "Không được sửa");
            Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
        }
    }

    [Fact]
    public async Task ShopStaffCannotReachTheSiblingShopOrTheArea()
    {
        await using var factory = new ApiFactory();
        var seed = await SeedPoisAsync(factory);
        await AddStaffAsync(factory, "shop-staff", seed.ShopA1);
        using var staff = await LoginAsync(factory, "shop-staff");

        using var own = await EditAsync(staff, seed.ShopA1, "Mô tả quán");
        Assert.Equal(HttpStatusCode.OK, own.StatusCode);
        foreach (var id in new[] { seed.ShopA2, seed.AreaA, seed.ShopB1 })
        {
            using var denied = await EditAsync(staff, id, "Không được sửa");
            Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
        }
    }

    [Fact]
    public async Task CascadeAlsoCoversTranslationsAndTts()
    {
        await using var factory = new ApiFactory();
        var seed = await SeedPoisAsync(factory);
        await AddStaffAsync(factory, "area-staff", seed.AreaA);
        using var staff = await LoginAsync(factory, "area-staff");

        using var own = await staff.PostAsJsonAsync("/api/audioqueue/enqueue", new { poiId = seed.ShopA1, text = "Xin chào", language = "vi" });
        Assert.NotEqual(HttpStatusCode.Forbidden, own.StatusCode);
        using var other = await staff.PostAsJsonAsync("/api/audioqueue/enqueue", new { poiId = seed.ShopB1, text = "Xin chào", language = "vi" });
        Assert.Equal(HttpStatusCode.Forbidden, other.StatusCode);
        using var tts = await staff.PostAsJsonAsync("/api/tts/generate", new { poiId = seed.ShopB1, text = "Xin chào", language = "vi" });
        Assert.Equal(HttpStatusCode.Forbidden, tts.StatusCode);
    }

    [Fact]
    public async Task StaffPoiListIsLimitedToTheirScope()
    {
        await using var factory = new ApiFactory();
        var seed = await SeedPoisAsync(factory);
        await AddStaffAsync(factory, "area-staff", seed.AreaA);
        await AddStaffAsync(factory, "shop-staff", seed.ShopA1);
        using var areaStaff = await LoginAsync(factory, "area-staff");
        using var shopStaff = await LoginAsync(factory, "shop-staff");
        using var anonymous = factory.CreateClient();

        static async Task<int[]> IdsAsync(HttpClient c) =>
            (await c.GetFromJsonAsync<JsonElement[]>("/api/poi"))!
                .Select(p => p.GetProperty("id").GetInt32()).Order().ToArray();

        Assert.Equal(new[] { seed.AreaA, seed.ShopA1, seed.ShopA2 }.Order(), await IdsAsync(areaStaff));
        Assert.Equal(new[] { seed.ShopA1 }, await IdsAsync(shopStaff));
        // Khách (ứng dụng MAUI) vẫn thấy toàn bộ POI đã duyệt, không bị thu hẹp theo Staff.
        var publicIds = await IdsAsync(anonymous);
        Assert.Subset(publicIds.ToHashSet(), new[] { seed.AreaA, seed.AreaB, seed.ShopA1, seed.ShopA2, seed.ShopB1 }.ToHashSet());
    }

    [Fact]
    public async Task AreasListShowsStaffWithTheirScope()
    {
        await using var factory = new ApiFactory();
        var seed = await SeedPoisAsync(factory);
        await AddStaffAsync(factory, "area-staff", seed.AreaA);
        await AddStaffAsync(factory, "shop-staff", seed.ShopA2);
        using var admin = factory.CreateClient();
        await factory.AuthenticateAsAdminAsync(admin);

        var areas = (await admin.GetFromJsonAsync<JsonElement[]>("/api/accounts/areas"))!;
        // Hai khu của test cộng khu Vĩnh Khánh có sẵn trong database mới.
        Assert.Equal(3, areas.Length);
        var seeded = Assert.Single(areas, x => x.GetProperty("name").GetString() == "Phố ẩm thực Vĩnh Khánh");
        Assert.Equal(7, seeded.GetProperty("shops").GetArrayLength());
        Assert.Equal(0, seeded.GetProperty("staff").GetArrayLength());
        var a= Assert.Single(areas, x => x.GetProperty("id").GetInt32() == seed.AreaA);
        Assert.Equal(2, a.GetProperty("shops").GetArrayLength());
        var staff = a.GetProperty("staff").EnumerateArray().ToList();
        Assert.Equal(2, staff.Count);
        var whole = Assert.Single(staff, s => s.GetProperty("username").GetString() == "area-staff");
        Assert.Equal("area", whole.GetProperty("scope").GetString());
        var one = Assert.Single(staff, s => s.GetProperty("username").GetString() == "shop-staff");
        Assert.Equal("shop", one.GetProperty("scope").GetString());
        Assert.Equal("Quán A2", one.GetProperty("shopName").GetString());
        var b = Assert.Single(areas, x => x.GetProperty("id").GetInt32() == seed.AreaB);
        Assert.Equal(0, b.GetProperty("staff").GetArrayLength());
        Assert.DoesNotContain("passwordHash", JsonSerializer.Serialize(areas), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task PeopleListCarriesScopeAndNeverThePasswordHash()
    {
        await using var factory = new ApiFactory();
        var seed = await SeedPoisAsync(factory);
        await AddStaffAsync(factory, "shop-staff", seed.ShopB1);
        using var admin = factory.CreateClient();
        await factory.AuthenticateAsAdminAsync(admin);

        using var response = await admin.GetAsync("/api/accounts/people");
        var raw = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("passwordHash", raw, StringComparison.OrdinalIgnoreCase);
        var people = JsonSerializer.Deserialize<JsonElement[]>(raw)!;
        var shop = Assert.Single(people, p => p.GetProperty("username").GetString() == "shop-staff");
        Assert.Equal("shop", shop.GetProperty("scope").GetString());
        Assert.Equal("Quán B1", shop.GetProperty("shopName").GetString());
        Assert.Equal("Khu B", shop.GetProperty("areaName").GetString());
        var admins = Assert.Single(people, p => p.GetProperty("username").GetString() == "test-admin");
        Assert.Equal(JsonValueKind.Null, admins.GetProperty("scope").ValueKind);
    }

    [Fact]
    public async Task AssignMovesAStaffBetweenAreaShopAndNothing()
    {
        await using var factory = new ApiFactory();
        var seed = await SeedPoisAsync(factory);
        await AddStaffAsync(factory, "movable", seed.AreaA);
        using var admin = factory.CreateClient();
        await factory.AuthenticateAsAdminAsync(admin);
        var id = await IdOfAsync(admin, "movable");

        using var toShop = await admin.PutAsJsonAsync($"/api/accounts/{id}/assignment", new { poiId = seed.ShopB1 });
        Assert.Equal(HttpStatusCode.OK, toShop.StatusCode);
        var shop = await toShop.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("shop", shop.GetProperty("scope").GetString());
        Assert.Equal(seed.AreaB, shop.GetProperty("areaId").GetInt32());

        using var toArea = await admin.PutAsJsonAsync($"/api/accounts/{id}/assignment", new { poiId = seed.AreaB });
        Assert.Equal("area", (await toArea.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("scope").GetString());

        using var removed = await admin.DeleteAsync($"/api/accounts/{id}/assignment");
        Assert.Equal(HttpStatusCode.OK, removed.StatusCode);
        var none = await removed.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(JsonValueKind.Null, none.GetProperty("poiId").ValueKind);
        Assert.Equal(JsonValueKind.Null, none.GetProperty("scope").ValueKind);
    }

    [Fact]
    public async Task CreateStaffIsAssignedAndCanLogIn()
    {
        await using var factory = new ApiFactory();
        var seed = await SeedPoisAsync(factory);
        using var admin = factory.CreateClient();
        await factory.AuthenticateAsAdminAsync(admin);

        using var created = await admin.PostAsJsonAsync("/api/accounts/staff",
            new { username = "new-area-staff", password = StaffPassword, fullName = "Người mới", poiId = seed.AreaA });
        Assert.Equal(HttpStatusCode.OK, created.StatusCode);
        var person = await created.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("area", person.GetProperty("scope").GetString());
        Assert.Equal("Staff", person.GetProperty("role").GetString());

        using var staff = await LoginAsync(factory, "new-area-staff");
        using var edit = await EditAsync(staff, seed.ShopA2, "Staff mới sửa");
        Assert.Equal(HttpStatusCode.OK, edit.StatusCode);
    }

    [Fact]
    public async Task ValidationRulesReturnVietnamese400()
    {
        await using var factory = new ApiFactory();
        var seed = await SeedPoisAsync(factory);
        int hiddenShop;
        await using (var db = factory.OpenDatabaseContext())
        {
            var hidden = new Poi { Name = "Quán ẩn", ParentPoiId = seed.AreaA, IsActive = false };
            db.Pois.Add(hidden);
            await db.SaveChangesAsync();
            hiddenShop = hidden.Id;
        }

        await AddStaffAsync(factory, "someone", seed.AreaA);
        using var admin = factory.CreateClient();
        await factory.AuthenticateAsAdminAsync(admin);
        var staffId = await IdOfAsync(admin, "someone");
        var adminId = await IdOfAsync(admin, "test-admin");

        // Phạm vi phải tồn tại và đang hoạt động.
        foreach (var poiId in new int?[] { 99999, hiddenShop, null })
        {
            using var missing = await admin.PutAsJsonAsync($"/api/accounts/{staffId}/assignment", new { poiId });
            Assert.Equal(HttpStatusCode.BadRequest, missing.StatusCode);
            Assert.Contains("đang hoạt động", await MessageAsync(missing));
        }

        using var createMissing = await admin.PostAsJsonAsync("/api/accounts/staff",
            new { username = "x-staff", password = StaffPassword, fullName = "X", poiId = 99999 });
        Assert.Equal(HttpStatusCode.BadRequest, createMissing.StatusCode);

        using var shortPassword = await admin.PostAsJsonAsync("/api/accounts/staff",
            new { username = "x-staff", password = "short", fullName = "X", poiId = seed.AreaA });
        Assert.Equal(HttpStatusCode.BadRequest, shortPassword.StatusCode);

        using var duplicate = await admin.PostAsJsonAsync("/api/accounts/staff",
            new { username = "someone", password = StaffPassword, fullName = "X", poiId = seed.AreaA });
        Assert.Equal(HttpStatusCode.BadRequest, duplicate.StatusCode);

        // Admin không được giao phụ trách.
        using var assignAdmin = await admin.PutAsJsonAsync($"/api/accounts/{adminId}/assignment", new { poiId = seed.AreaA });
        Assert.Equal(HttpStatusCode.BadRequest, assignAdmin.StatusCode);
        Assert.Contains("Staff", await MessageAsync(assignAdmin));

        // Không tự khóa mình, và không khóa Admin hoạt động cuối cùng.
        using var self = await admin.PutAsJsonAsync($"/api/accounts/{adminId}/active", new { isActive = false });
        Assert.Equal(HttpStatusCode.BadRequest, self.StatusCode);
        Assert.Contains("chính mình", await MessageAsync(self));

        await using (var db = factory.OpenDatabaseContext())
        {
            db.AdminUsers.Add(new AdminUser
            {
                Username = "second-admin", FullName = "Admin 2", Role = "Admin",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(StaffPassword), CreatedAt = DateTime.UtcNow
            });
            await db.SaveChangesAsync();
        }

        var secondId = await IdOfAsync(admin, "second-admin");
        using var lockSecond = await admin.PutAsJsonAsync($"/api/accounts/{secondId}/active", new { isActive = false });
        Assert.Equal(HttpStatusCode.OK, lockSecond.StatusCode);

        // second-admin đã khóa, test-admin là Admin duy nhất còn hoạt động: mở khóa rồi khóa lại second-admin phải qua,
        // còn khóa Admin cuối cùng thì chặn (kiểm tra bằng client Admin thứ hai).
        using var unlock = await admin.PutAsJsonAsync($"/api/accounts/{secondId}/active", new { isActive = true });
        Assert.Equal(HttpStatusCode.OK, unlock.StatusCode);
        using var secondClient = factory.CreateClient();
        using var login = await secondClient.PostAsJsonAsync("/api/Auth/login", new { username = "second-admin", password = StaffPassword });
        login.EnsureSuccessStatusCode();
        secondClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            (await login.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("token").GetString());
        using var lockFirst = await secondClient.PutAsJsonAsync($"/api/accounts/{adminId}/active", new { isActive = false });
        Assert.Equal(HttpStatusCode.OK, lockFirst.StatusCode);
        using var lockLast = await secondClient.PutAsJsonAsync($"/api/accounts/{secondId}/active", new { isActive = false });
        Assert.Equal(HttpStatusCode.BadRequest, lockLast.StatusCode);
    }

    [Fact]
    public async Task ActivatingAStaffWithoutAScopeIsRejectedAndDeactivateWorks()
    {
        await using var factory = new ApiFactory();
        var seed = await SeedPoisAsync(factory);
        await AddStaffAsync(factory, "no-scope", null, isActive: false);
        await AddStaffAsync(factory, "scoped", seed.ShopA1);
        using var admin = factory.CreateClient();
        await factory.AuthenticateAsAdminAsync(admin);

        var noScope = await IdOfAsync(admin, "no-scope");
        using var activate = await admin.PutAsJsonAsync($"/api/accounts/{noScope}/active", new { isActive = true });
        Assert.Equal(HttpStatusCode.BadRequest, activate.StatusCode);

        var scoped = await IdOfAsync(admin, "scoped");
        using var lockIt = await admin.PutAsJsonAsync($"/api/accounts/{scoped}/active", new { isActive = false });
        Assert.False((await lockIt.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("isActive").GetBoolean());
    }

    [Fact]
    public async Task OnlyAdminsReachTheAccountEndpoints()
    {
        await using var factory = new ApiFactory();
        var seed = await SeedPoisAsync(factory);
        await AddStaffAsync(factory, "area-staff", seed.AreaA);
        using var staff = await LoginAsync(factory, "area-staff");
        using var anonymous = factory.CreateClient();

        foreach (var client in new[] { staff, anonymous })
        {
            var expected = ReferenceEquals(client, anonymous) ? HttpStatusCode.Unauthorized : HttpStatusCode.Forbidden;
            Assert.Equal(expected, (await client.GetAsync("/api/accounts/areas")).StatusCode);
            Assert.Equal(expected, (await client.GetAsync("/api/accounts/people")).StatusCode);
            Assert.Equal(expected, (await client.PutAsJsonAsync("/api/accounts/1/assignment", new { poiId = seed.AreaA })).StatusCode);
            Assert.Equal(expected, (await client.DeleteAsync("/api/accounts/1/assignment")).StatusCode);
            Assert.Equal(expected, (await client.PostAsJsonAsync("/api/accounts/staff",
                new { username = "hack", password = StaffPassword, poiId = seed.AreaA })).StatusCode);
            Assert.Equal(expected, (await client.PutAsJsonAsync("/api/accounts/1/active", new { isActive = false })).StatusCode);
        }
    }

    private static async Task<int> IdOfAsync(HttpClient admin, string username)
    {
        var people = (await admin.GetFromJsonAsync<JsonElement[]>("/api/accounts/people"))!;
        return Assert.Single(people, p => p.GetProperty("username").GetString() == username).GetProperty("id").GetInt32();
    }
}
