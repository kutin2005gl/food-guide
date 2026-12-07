using WebAdmin.Services;
using Xunit;

namespace WebAPI.Tests;

public sealed class PoiGroupingTests
{
    [Fact]
    public void ShopsAreGroupedUnderTheirAreaWithTheAreaFirst()
    {
        var pois = new[]
        {
            Poi(3, "Ốc B", "TP. Hồ Chí Minh", parent: 1, parentName: "Phố Vĩnh Khánh"),
            Poi(1, "Phố Vĩnh Khánh", "TP. Hồ Chí Minh", category: "pho_am_thuc", children: 2),
            Poi(2, "Ốc A", "TP. Hồ Chí Minh", parent: 1, parentName: "Phố Vĩnh Khánh"),
            Poi(9, "Quán lẻ", "TP. Hồ Chí Minh"),
        };

        var groups = PoiGrouping.Build(pois);

        Assert.Equal(["Phố Vĩnh Khánh", PoiGroup.OrphanTitle], groups.Select(g => g.Title));
        Assert.Equal(["Phố Vĩnh Khánh", "Ốc A", "Ốc B"], groups[0].Items.Select(p => p.Name));
        Assert.Equal(["Quán lẻ"], groups[1].Items.Select(p => p.Name));
    }

    [Fact]
    public void AShopWhoseAreaIsNotInTheListStillGetsItsAreasName()
    {
        var groups = PoiGrouping.Build([Poi(5, "Quán Cồn Hến", "Huế", parent: 4, parentName: "Khu ẩm thực Cồn Hến")]);

        var group = Assert.Single(groups);
        Assert.Equal("Khu ẩm thực Cồn Hến", group.Title);
        Assert.Equal(4, group.AreaId);
    }

    [Fact]
    public void GroupsAreOrderedByProvinceWithUnknownProvinceLast()
    {
        var groups = PoiGrouping.Build(
        [
            Poi(1, "Khu không rõ", null, category: "cho"),
            Poi(2, "Khu Huế", "Huế", category: "cho"),
            Poi(3, "Khu Cần Thơ", "Cần Thơ", category: "cho"),
        ]);

        Assert.Equal(["Khu Cần Thơ", "Khu Huế", "Khu không rõ"], groups.Select(g => g.Title));
    }

    [Fact]
    public void HaversineMatchesAKnownDistance()
    {
        // Hồ Gươm → Nhà thờ Lớn Hà Nội, khoảng 0,5 km theo đường chim bay.
        var meters = GeoMath.HaversineMeters(21.0287, 105.8522, 21.0287, 105.8570);

        Assert.InRange(meters, 480, 580);
        Assert.Equal(0, GeoMath.HaversineMeters(10, 106, 10, 106), 6);
    }

    [Fact]
    public void RouteLengthSumsConsecutiveLegsAndSkipsStopsWithoutCoordinates()
    {
        var a = Poi(1, "A", "Huế", lat: 16.46, lng: 107.59);
        var b = Poi(2, "B", "Huế", lat: 16.47, lng: 107.59);
        var c = Poi(3, "C", "Huế", lat: 16.47, lng: 107.60);
        var unset = Poi(4, "Chưa có tọa độ", "Huế");

        var length = GeoMath.RouteMeters([a, unset, b, c]);

        Assert.NotNull(length);
        Assert.Equal(GeoMath.HaversineMeters(16.46, 107.59, 16.47, 107.59) + GeoMath.HaversineMeters(16.47, 107.59, 16.47, 107.60),
            length!.Value, 6);
        Assert.Null(GeoMath.RouteMeters([a]));
        Assert.Null(GeoMath.RouteMeters([a, unset]));
    }

    [Theory]
    [InlineData(420, "420 m")]
    [InlineData(999, "1000 m")]
    [InlineData(1250, "1,3 km")]
    [InlineData(12000, "12,0 km")]
    public void LengthIsWrittenInMetersOrKilometersWithAVietnameseDecimalComma(double meters, string expected) =>
        Assert.Equal(expected, GeoMath.FormatLength(meters));

    private static PoiNode Poi(int id, string name, string? province, string? category = null, int? parent = null,
        string? parentName = null, int children = 0, double lat = 0, double lng = 0) => new()
    {
        Id = id, Name = name, Province = province, Category = category, ParentPoiId = parent, ParentName = parentName,
        ChildCount = children, IsVerified = true, Latitude = lat, Longitude = lng,
    };
}
