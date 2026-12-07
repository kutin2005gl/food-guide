using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using WebAPI.Data;
using WebAPI.Models.Entities;
using Xunit;

namespace WebAPI.Tests;

public sealed class PoiHierarchyTests
{
    private const string AreaName = "Phố ẩm thực Vĩnh Khánh";

    private static object NewPoi(string name, int? parent = null, string? province = null, string? category = null) => new
    {
        name,
        description = "Mô tả",
        latitude = 10.76,
        longitude = 106.70,
        radiusMeters = 40,
        parentPoiId = parent,
        province,
        category
    };

    private static async Task<int> CreateAsync(HttpClient admin, object body)
    {
        using var response = await admin.PostAsJsonAsync("/api/poi", body);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
    }

    private static async Task<string> MessageAsync(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("message").GetString()!;

    private static async Task<HttpClient> StaffClientAsync(ApiFactory factory, int poiId)
    {
        await using (var db = factory.OpenDatabaseContext())
        {
            db.AdminUsers.Add(new AdminUser
            {
                Username = "hier-staff",
                FullName = "Nhân viên",
                Role = "Staff",
                PoiId = poiId,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("Staff-test-password")
            });
            await db.SaveChangesAsync();
        }

        var staff = factory.CreateClient();
        using var login = await staff.PostAsJsonAsync("/api/Auth/login",
            new { username = "hier-staff", password = "Staff-test-password" });
        login.EnsureSuccessStatusCode();
        staff.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            (await login.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("token").GetString());
        return staff;
    }

    [Fact]
    public async Task ShopUnderAnAreaIsLinkedAndReportedWithParentNameChildCountAndTranslationCount()
    {
        await using var factory = new ApiFactory();
        using var admin = factory.CreateClient();
        await factory.AuthenticateAsAdminAsync(admin);

        var area = await CreateAsync(admin, NewPoi("Khu thử", province: "Đà Nẵng", category: "street"));
        var shop = await CreateAsync(admin, NewPoi("Quán thử", parent: area));
        await using (var db = factory.OpenDatabaseContext())
        {
            db.Translations.Add(new Translation { PoiId = shop, Language = "vi", Text = "Xin chào" });
            db.Translations.Add(new Translation { PoiId = shop, Language = "en", Text = "Hello" });
            await db.SaveChangesAsync();
        }

        var shopJson = await admin.GetFromJsonAsync<JsonElement>($"/api/poi/{shop}");
        Assert.Equal(area, shopJson.GetProperty("parentPoiId").GetInt32());
        Assert.Equal("Khu thử", shopJson.GetProperty("parentName").GetString());
        Assert.Equal(0, shopJson.GetProperty("childCount").GetInt32());
        Assert.Equal(2, shopJson.GetProperty("translationCount").GetInt32());

        var areaJson = await admin.GetFromJsonAsync<JsonElement>($"/api/poi/{area}");
        Assert.Equal(1, areaJson.GetProperty("childCount").GetInt32());
        Assert.Equal(JsonValueKind.Null, areaJson.GetProperty("parentPoiId").ValueKind);

        // The app plays the highest Priority among the POIs it is inside: the shop must beat its area.
        Assert.True(shopJson.GetProperty("priority").GetInt32() > areaJson.GetProperty("priority").GetInt32());
        var list = await admin.GetFromJsonAsync<JsonElement>("/api/poi");
        int PriorityOf(int id) => list.EnumerateArray().Single(p => p.GetProperty("id").GetInt32() == id)
            .GetProperty("priority").GetInt32();
        Assert.True(PriorityOf(shop) > PriorityOf(area));
    }

    [Fact]
    public async Task ParentMustExistBeActiveBeAnAreaAndNotBeThePoiItself()
    {
        await using var factory = new ApiFactory();
        using var admin = factory.CreateClient();
        await factory.AuthenticateAsAdminAsync(admin);
        var area = await CreateAsync(admin, NewPoi("Khu A", province: "Cần Thơ"));
        var shop = await CreateAsync(admin, NewPoi("Quán A", parent: area));
        var hiddenArea = await CreateAsync(admin, NewPoi("Khu ẩn", province: "Cần Thơ"));
        await using (var db = factory.OpenDatabaseContext())
        {
            await db.Pois.Where(p => p.Id == hiddenArea).ExecuteUpdateAsync(s => s.SetProperty(p => p.IsActive, false));
        }

        using var missing = await admin.PostAsJsonAsync("/api/poi", NewPoi("Quán mồ côi", parent: 99999));
        Assert.Equal(HttpStatusCode.BadRequest, missing.StatusCode);
        Assert.False(string.IsNullOrWhiteSpace(await MessageAsync(missing)));

        using var inactive = await admin.PostAsJsonAsync("/api/poi", NewPoi("Quán khu ẩn", parent: hiddenArea));
        Assert.Equal(HttpStatusCode.BadRequest, inactive.StatusCode);

        using var underShop = await admin.PostAsJsonAsync("/api/poi", NewPoi("Quán con", parent: shop));
        Assert.Equal(HttpStatusCode.BadRequest, underShop.StatusCode);

        using var self = await admin.PutAsJsonAsync($"/api/poi/{area}", new
        {
            id = area, name = "Khu A", description = "x", latitude = 10.0, longitude = 106.0, radiusMeters = 30, parentPoiId = area
        });
        Assert.Equal(HttpStatusCode.BadRequest, self.StatusCode);

        using var moveUnderShop = await admin.PutAsJsonAsync($"/api/poi/{shop}", new
        {
            id = shop, name = "Quán A", description = "x", latitude = 10.0, longitude = 106.0, radiusMeters = 30, parentPoiId = shop
        });
        Assert.Equal(HttpStatusCode.BadRequest, moveUnderShop.StatusCode);
    }

    [Fact]
    public async Task AreaThatHasShopsCannotBecomeAShop()
    {
        await using var factory = new ApiFactory();
        using var admin = factory.CreateClient();
        await factory.AuthenticateAsAdminAsync(admin);
        var area = await CreateAsync(admin, NewPoi("Khu B", province: "Huế"));
        var otherArea = await CreateAsync(admin, NewPoi("Khu C", province: "Huế"));
        await CreateAsync(admin, NewPoi("Quán B", parent: area));

        using var response = await admin.PutAsJsonAsync($"/api/poi/{area}", new
        {
            id = area, name = "Khu B", description = "x", latitude = 10.0, longitude = 106.0, radiusMeters = 30, parentPoiId = otherArea
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("quán", await MessageAsync(response));
        var stored = await admin.GetFromJsonAsync<JsonElement>($"/api/poi/{area}");
        Assert.Equal(JsonValueKind.Null, stored.GetProperty("parentPoiId").ValueKind);
    }

    [Fact]
    public async Task ShopProvinceAlwaysComesFromItsAreaOnCreateAndUpdate()
    {
        await using var factory = new ApiFactory();
        using var admin = factory.CreateClient();
        await factory.AuthenticateAsAdminAsync(admin);
        var hue = await CreateAsync(admin, NewPoi("Khu Huế", province: "Huế"));
        var cantho = await CreateAsync(admin, NewPoi("Khu Cần Thơ", province: "Cần Thơ"));

        var shop = await CreateAsync(admin, NewPoi("Quán tỉnh", parent: hue, province: "Hà Nội"));
        Assert.Equal("Huế", (await admin.GetFromJsonAsync<JsonElement>($"/api/poi/{shop}")).GetProperty("province").GetString());

        using var moved = await admin.PutAsJsonAsync($"/api/poi/{shop}", new
        {
            id = shop, name = "Quán tỉnh", description = "x", latitude = 10.0, longitude = 106.0, radiusMeters = 30,
            parentPoiId = cantho, province = "Hà Nội"
        });
        moved.EnsureSuccessStatusCode();
        Assert.Equal("Cần Thơ", (await admin.GetFromJsonAsync<JsonElement>($"/api/poi/{shop}")).GetProperty("province").GetString());

        using var renamedProvince = await admin.PutAsJsonAsync($"/api/poi/{cantho}", new
        {
            id = cantho, name = "Khu Cần Thơ", description = "x", latitude = 10.0, longitude = 106.0, radiusMeters = 30,
            province = "Đà Nẵng"
        });
        renamedProvince.EnsureSuccessStatusCode();
        Assert.Equal("Đà Nẵng", (await admin.GetFromJsonAsync<JsonElement>($"/api/poi/{shop}")).GetProperty("province").GetString());
    }

    [Fact]
    public async Task StaffCannotChangeParentProvinceCategoryAddressOrOpeningHours()
    {
        await using var factory = new ApiFactory();
        using var admin = factory.CreateClient();
        await factory.AuthenticateAsAdminAsync(admin);
        var area = await CreateAsync(admin, NewPoi("Khu D", province: "Huế"));
        var otherArea = await CreateAsync(admin, NewPoi("Khu E", province: "Cần Thơ"));
        var shop = await CreateAsync(admin, new
        {
            name = "Quán D", description = "x", latitude = 10.0, longitude = 106.0, radiusMeters = 30,
            parentPoiId = area, category = "street", address = "1 Đường A", openingHours = "08:00-22:00"
        });
        using var staff = await StaffClientAsync(factory, shop);

        using var response = await staff.PutAsJsonAsync($"/api/poi/{shop}", new
        {
            id = shop, name = "Quán D mới", description = "mô tả mới", latitude = 10.5, longitude = 106.5, radiusMeters = 45,
            parentPoiId = otherArea, province = "Hà Nội", category = "market", address = "Đổi địa chỉ", openingHours = "00:00"
        });
        response.EnsureSuccessStatusCode();

        var stored = await admin.GetFromJsonAsync<JsonElement>($"/api/poi/{shop}");
        Assert.Equal("Quán D mới", stored.GetProperty("name").GetString());
        Assert.Equal(45, stored.GetProperty("radiusMeters").GetDouble());
        Assert.Equal(area, stored.GetProperty("parentPoiId").GetInt32());
        Assert.Equal("Huế", stored.GetProperty("province").GetString());
        Assert.Equal("street", stored.GetProperty("category").GetString());
        Assert.Equal("1 Đường A", stored.GetProperty("address").GetString());
        Assert.Equal("08:00-22:00", stored.GetProperty("openingHours").GetString());
    }

    [Fact]
    public async Task DeletingAnAreaWithActiveShopsIsRejectedUntilTheShopsAreGone()
    {
        await using var factory = new ApiFactory();
        using var admin = factory.CreateClient();
        await factory.AuthenticateAsAdminAsync(admin);
        var area = await CreateAsync(admin, NewPoi("Khu F", province: "Huế"));
        var shopA = await CreateAsync(admin, NewPoi("Quán F1", parent: area));
        var shopB = await CreateAsync(admin, NewPoi("Quán F2", parent: area));

        using var rejected = await admin.DeleteAsync($"/api/poi/{area}");
        Assert.Equal(HttpStatusCode.BadRequest, rejected.StatusCode);
        Assert.Equal("Khu còn 2 quán, hãy chuyển hoặc xóa quán trước.", await MessageAsync(rejected));
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync($"/api/poi/{area}")).StatusCode);

        (await admin.DeleteAsync($"/api/poi/{shopA}")).EnsureSuccessStatusCode();
        (await admin.DeleteAsync($"/api/poi/{shopB}")).EnsureSuccessStatusCode();
        (await admin.DeleteAsync($"/api/poi/{area}")).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync($"/api/poi/{area}")).StatusCode);
    }

    [Fact]
    public async Task SeederLinksTheSevenShopsToAnExistingAreaAndNeverCreatesIt()
    {
        // An existing database (already migrated, never seeded), unlike a new one that is seeded with the area.
        await using var factory = new ApiFactory();
        await using (var existing = factory.OpenDatabaseContext())
            await existing.Database.MigrateAsync();
        using var client = factory.CreateClient();
        await using (var db = factory.OpenDatabaseContext())
        {
            Assert.False(await db.Pois.AnyAsync(p => p.Name == AreaName));
            Assert.All(await db.Pois.ToListAsync(), poi => Assert.Null(poi.ParentPoiId));
            VinhKhanhSeeder.StageUpsert(db);
            await db.SaveChangesAsync();
            Assert.False(await db.Pois.AnyAsync(p => p.Name == AreaName));
            Assert.All(await db.Pois.ToListAsync(), poi => Assert.Null(poi.ParentPoiId));

            db.Pois.Add(new Poi { Name = AreaName, Description = "Khu", Province = "TP. Hồ Chí Minh", Latitude = 10.76, Longitude = 106.70 });
            await db.SaveChangesAsync();
        }

        await using (var db = factory.OpenDatabaseContext())
        {
            VinhKhanhSeeder.StageUpsert(db);
            await db.SaveChangesAsync();
        }

        await using var verify = factory.OpenDatabaseContext();
        var area = await verify.Pois.SingleAsync(p => p.Name == AreaName);
        var shops = await verify.Pois.Where(p => p.ParentPoiId == area.Id).ToListAsync();
        Assert.Equal(7, shops.Count);
        Assert.All(shops, shop => Assert.Equal("TP. Hồ Chí Minh", shop.Province));
        Assert.Null(area.ParentPoiId);
    }
}
