using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FoodGuide.Shared;
using Microsoft.EntityFrameworkCore;
using WebAPI.Models.Entities;
using Xunit;

namespace WebAPI.Tests;

// Luật: một tour chỉ gồm điểm trong cùng một tỉnh/thành. Chỉ kiểm khi lưu; tour cũ vẫn đọc được.
public sealed class TourProvinceRuleTests
{
    private const string Route = "/api/tour";

    [Fact]
    public async Task MixedProvinceTourIsRejectedWithVietnameseMessageNamingTheProvinces()
    {
        await using var factory = new ApiFactory();
        using var admin = factory.CreateClient();
        await factory.AuthenticateAsAdminAsync(admin);
        var (hcm, danang) = await SeedAsync(factory);

        using var created = await admin.PostAsJsonAsync(Route, new { name = "Lẫn tỉnh", description = "", poiIds = new[] { hcm[0], danang[0] } });

        Assert.Equal(HttpStatusCode.BadRequest, created.StatusCode);
        var message = await created.Content.ReadAsStringAsync();
        Assert.Contains("Tour chỉ gồm điểm trong cùng một tỉnh/thành", message);
        Assert.Contains("TP. Hồ Chí Minh", message);
        Assert.Contains("Đà Nẵng", message);

        // Cập nhật một tour hợp lệ sang danh sách lẫn tỉnh cũng bị chặn và không đổi dữ liệu cũ.
        var tourId = await CreateAsync(admin, "Hợp lệ", hcm);
        using var updated = await admin.PutAsJsonAsync($"{Route}/{tourId}", new { name = "Hợp lệ", description = "", poiIds = new[] { hcm[0], danang[0] } });
        Assert.Equal(HttpStatusCode.BadRequest, updated.StatusCode);
        await using var db = factory.OpenDatabaseContext();
        Assert.Equal(hcm, await db.TourPois.Where(stop => stop.TourId == tourId).OrderBy(stop => stop.Order).Select(stop => stop.PoiId).ToArrayAsync());
    }

    [Fact]
    public async Task SameProvinceTourIsAcceptedEvenWhenNamesAreWrittenDifferently()
    {
        await using var factory = new ApiFactory();
        using var admin = factory.CreateClient();
        await factory.AuthenticateAsAdminAsync(admin);
        var (hcm, _) = await SeedAsync(factory);

        // "Sài Gòn" và "thành phố hồ chí minh" cùng là TP. Hồ Chí Minh sau khi chuẩn hóa.
        await using (var db = factory.OpenDatabaseContext())
        {
            var other = new Poi { Name = "Quán viết khác", Province = "  thành phố  hồ chí minh " };
            var legacy = new Poi { Name = "Quán tên cũ", Province = "Sài Gòn" };
            db.Pois.AddRange(other, legacy);
            await db.SaveChangesAsync();
            hcm = [.. hcm, other.Id, legacy.Id];
        }

        using var created = await admin.PostAsJsonAsync(Route, new { name = "Cùng tỉnh", description = "", poiIds = hcm });

        Assert.Equal(HttpStatusCode.OK, created.StatusCode);
        var tour = await created.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(hcm, tour.GetProperty("pois").EnumerateArray().Select(stop => stop.GetProperty("poiId").GetInt32()));
    }

    [Fact]
    public async Task ShopStopUsesItsAreasProvince()
    {
        await using var factory = new ApiFactory();
        using var admin = factory.CreateClient();
        await factory.AuthenticateAsAdminAsync(admin);
        var (hcm, danang) = await SeedAsync(factory);
        int shopId;
        await using (var db = factory.OpenDatabaseContext())
        {
            // Dữ liệu lệch: quán còn ghi tỉnh cũ nhưng khu chứa nó đã thuộc Đà Nẵng.
            var area = new Poi { Name = "Khu Đà Nẵng", Province = "Đà Nẵng", Category = "cho" };
            var shop = new Poi { Name = "Quán lệch", Province = "TP. Hồ Chí Minh", ParentPoi = area };
            db.Pois.AddRange(area, shop);
            await db.SaveChangesAsync();
            shopId = shop.Id;
        }

        using var mixed = await admin.PostAsJsonAsync(Route, new { name = "Quán + HCM", description = "", poiIds = new[] { hcm[0], shopId } });
        using var sameArea = await admin.PostAsJsonAsync(Route, new { name = "Quán + Đà Nẵng", description = "", poiIds = new[] { danang[0], shopId } });

        Assert.Equal(HttpStatusCode.BadRequest, mixed.StatusCode);
        Assert.Equal(HttpStatusCode.OK, sameArea.StatusCode);
    }

    [Fact]
    public async Task InactiveStopIsRejected()
    {
        await using var factory = new ApiFactory();
        using var admin = factory.CreateClient();
        await factory.AuthenticateAsAdminAsync(admin);
        var (hcm, _) = await SeedAsync(factory);
        await using (var db = factory.OpenDatabaseContext())
        {
            (await db.Pois.FindAsync(hcm[1]))!.IsActive = false;
            await db.SaveChangesAsync();
        }

        using var created = await admin.PostAsJsonAsync(Route, new { name = "Có điểm đã ngừng", description = "", poiIds = hcm });

        Assert.Equal(HttpStatusCode.BadRequest, created.StatusCode);
        Assert.Contains("ngừng hoạt động", await created.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task ExistingMixedProvinceTourStillListsForVisitorsAndAdmin()
    {
        await using var factory = new ApiFactory();
        using var visitor = factory.CreateClient();
        using var admin = factory.CreateClient();
        await factory.AuthenticateAsAdminAsync(admin);
        var (hcm, danang) = await SeedAsync(factory);
        int legacyId;
        await using (var db = factory.OpenDatabaseContext())
        {
            // Tour lưu từ trước luật mới, ghi thẳng vào DB.
            var legacy = new Tour
            {
                Name = "Tour cũ lẫn tỉnh",
                TourPois = [new TourPoi { PoiId = hcm[0], Order = 1 }, new TourPoi { PoiId = danang[0], Order = 2 }]
            };
            db.Tours.Add(legacy);
            await db.SaveChangesAsync();
            legacyId = legacy.Id;
        }

        foreach (var client in new[] { visitor, admin })
        {
            var tours = (await client.GetFromJsonAsync<JsonElement[]>(Route))!;
            var legacyTour = Assert.Single(tours, tour => tour.GetProperty("id").GetInt32() == legacyId);
            Assert.Equal(new[] { hcm[0], danang[0] },
                legacyTour.GetProperty("pois").EnumerateArray().Select(stop => stop.GetProperty("poiId").GetInt32()));
        }
    }

    [Theory]
    [InlineData("TP. Hồ Chí Minh", "Thành phố Hồ Chí Minh", true)]
    [InlineData("Đà Nẵng", "Đà Nẵng · Hội An", true)]
    [InlineData("Hội An", "Quảng Nam", true)]
    [InlineData("Huế", "Thừa Thiên Huế", true)]
    [InlineData("Hà Nội", "Hải Phòng", false)]
    [InlineData("", "TP. Hồ Chí Minh", false)]
    public void ProvinceNamesAreComparedAfterNormalization(string first, string second, bool same) =>
        Assert.Equal(same, RegionCatalog.ComparisonKey(first) == RegionCatalog.ComparisonKey(second));

    // Tên không có trong danh mục không được gộp chung thành một "Chưa rõ tỉnh".
    [Theory]
    [InlineData("Atlantis", "El Dorado", false)]
    [InlineData("Tỉnh Atlantis", "  ATLANTIS ", true)]
    [InlineData(null, "", true)]
    [InlineData(null, "Atlantis", false)]
    public void UnrecognisedProvinceNamesStayDistinct(string? first, string? second, bool same) =>
        Assert.Equal(same, RegionCatalog.ComparisonKey(first) == RegionCatalog.ComparisonKey(second));

    private static async Task<(int[] Hcm, int[] DaNang)> SeedAsync(ApiFactory factory)
    {
        await using var db = factory.OpenDatabaseContext();
        var hcm = new[] { "Ốc A", "Ốc B", "Ốc C" }.Select(name => new Poi { Name = name, Province = "TP. Hồ Chí Minh" }).ToArray();
        var danang = new[] { "Mì Quảng A", "Mì Quảng B" }.Select(name => new Poi { Name = name, Province = "Đà Nẵng" }).ToArray();
        db.Pois.AddRange(hcm);
        db.Pois.AddRange(danang);
        await db.SaveChangesAsync();
        return (hcm.Select(poi => poi.Id).ToArray(), danang.Select(poi => poi.Id).ToArray());
    }

    private static async Task<int> CreateAsync(HttpClient admin, string name, int[] poiIds)
    {
        using var response = await admin.PostAsJsonAsync(Route, new { name, description = "", poiIds });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
    }
}
