using FoodGuide.Shared;
using WebAdmin.Services;
using Xunit;

namespace WebAPI.Tests;

public sealed class ProvinceCountsTests
{
    [Fact]
    public void CountsItemsPerProvinceAndRegion()
    {
        var tours = new[] { "Hà Nội", "TP. Hồ Chí Minh", "Sài Gòn", "Đà Nẵng", null }.Select(RegionCatalog.Resolve);

        var counts = ProvinceCounts.From(tours);

        Assert.Equal(2, counts["ho-chi-minh"]);
        Assert.Equal(1, counts["ha-noi"]);
        Assert.Equal(1, counts[RegionCatalog.UnknownProvinceKey]);
        Assert.False(counts.ContainsKey("hue"));
        Assert.Equal(1, ProvinceCounts.InRegion(counts, Region.North));
        Assert.Equal(1, ProvinceCounts.InRegion(counts, Region.Central));
        Assert.Equal(2, ProvinceCounts.InRegion(counts, Region.South));
        // Toàn quốc gồm cả tour chưa rõ tỉnh nên khớp tổng số tour.
        Assert.Equal(5, ProvinceCounts.InRegion(counts, null));
    }

    [Fact]
    public void NoItemsMeansZeroEverywhere()
    {
        var counts = ProvinceCounts.From([]);

        Assert.Empty(counts);
        Assert.Equal(0, ProvinceCounts.InRegion(counts, null));
        Assert.Equal(0, ProvinceCounts.InRegion(counts, Region.North));
    }
}
