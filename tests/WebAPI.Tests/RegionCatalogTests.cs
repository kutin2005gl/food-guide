using FoodGuide.Shared;
using Xunit;

namespace WebAPI.Tests;

public sealed class RegionCatalogTests
{
    [Fact]
    public void CatalogCoversThirtyFourProvincesWithUniqueKeys()
    {
        Assert.Equal(34, RegionCatalog.All.Count);
        Assert.Equal(34, RegionCatalog.All.Select(p => p.Key).Distinct().Count());
        Assert.Equal(15, RegionCatalog.All.Count(p => p.Region == Region.North));
        Assert.Equal(11, RegionCatalog.All.Count(p => p.Region == Region.Central));
        Assert.Equal(8, RegionCatalog.All.Count(p => p.Region == Region.South));
    }

    [Theory]
    [InlineData("Thành phố Hà Nội", "Hà Nội", Region.North)]
    [InlineData("Thành phố Huế", "Huế", Region.Central)]
    [InlineData("Thành phố Đà Nẵng", "Đà Nẵng · Hội An", Region.Central)]
    [InlineData("Thành phố Hồ Chí Minh", "TP. Hồ Chí Minh", Region.South)]
    [InlineData("Thành phố Cần Thơ", "Cần Thơ", Region.South)]
    [InlineData("Tỉnh Quảng Ninh", "Quảng Ninh", Region.North)]
    [InlineData("Tỉnh Đắk Lắk", "Đắk Lắk", Region.Central)]
    [InlineData("Tỉnh An Giang", "An Giang", Region.South)]
    public void ResolvesProvinceNamesAsStoredInDatabase(string stored, string display, Region region)
    {
        var info = RegionCatalog.Resolve(stored);
        Assert.Equal(display, info.Name);
        Assert.Equal(region, info.Region);
    }

    [Theory]
    [InlineData("  hà   nội ")]
    [InlineData("HÀ NỘI")]
    [InlineData("ha noi")]
    [InlineData("Tỉnh Hà Nội")]
    [InlineData("thành phố hà nội")]
    public void MatchingIgnoresPrefixCaseSpacingAndDiacritics(string stored)
    {
        Assert.Equal("ha-noi", RegionCatalog.Resolve(stored).Key);
    }

    [Theory]
    [InlineData("Hội An")]
    [InlineData("Quảng Nam")]
    [InlineData("Thành phố Hội An")]
    [InlineData("Đà Nẵng · Hội An")]
    public void HoiAnBelongsToDaNang(string stored)
    {
        Assert.Equal("da-nang", RegionCatalog.Resolve(stored).Key);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("Atlantis")]
    public void UnknownOrMissingProvinceIsKeptNotHidden(string? stored)
    {
        var info = RegionCatalog.Resolve(stored);
        Assert.Same(RegionCatalog.Unknown, info);
        Assert.Equal("Chưa rõ tỉnh", info.Name);
        Assert.Equal(Region.Unknown, info.Region);
    }

    [Fact]
    public void EveryProvinceKeyAndNameResolvesToItself()
    {
        foreach (var province in RegionCatalog.All)
        {
            Assert.Same(province, RegionCatalog.FindByKey(province.Key));
            Assert.Equal(province.Key, RegionCatalog.Resolve(province.Key.Replace('-', ' ')).Key);
        }
    }

    [Theory]
    [InlineData("bac", Region.North)]
    [InlineData("TRUNG", Region.Central)]
    [InlineData("nam", Region.South)]
    public void RegionSlugsRoundTrip(string slug, Region region)
    {
        Assert.Equal(region, RegionCatalog.ParseRegionSlug(slug));
        Assert.Equal(slug.ToLowerInvariant(), RegionCatalog.RegionSlug(region));
        Assert.Null(RegionCatalog.ParseRegionSlug("khac"));
    }

    [Fact]
    public void FoldRemovesVietnameseDiacritics()
    {
        Assert.Equal("pho bia ta hien", RegionCatalog.Fold("Phố bia Tạ Hiện"));
        Assert.Equal("duong dong khoi", RegionCatalog.Fold("Đường  Đồng Khởi"));
    }
}
