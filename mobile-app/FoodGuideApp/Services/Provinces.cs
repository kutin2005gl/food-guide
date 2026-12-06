namespace FoodGuideApp.Services;

internal sealed record Province(string Name, double Latitude, double Longitude);

internal static class Provinces
{
    private const string PreferenceKey = "location_province";

    // The 34 provincial-level units in Resolution 202/2025/QH15.
    // Representative points are approximate and used for regional map centring.
    public static IReadOnlyList<Province> All { get; } =
    [
        new("An Giang", 10.20, 104.99),
        new("Bắc Ninh", 21.27, 106.16),
        new("Cà Mau", 9.21, 105.25),
        new("Cần Thơ", 9.80, 105.72),
        new("Cao Bằng", 22.76, 106.18),
        new("Đà Nẵng", 15.75, 108.10),
        new("Đắk Lắk", 12.97, 108.60),
        new("Điện Biên", 21.72, 103.15),
        new("Đồng Nai", 11.46, 106.93),
        new("Đồng Tháp", 10.48, 105.87),
        new("Gia Lai", 14.02, 108.65),
        new("Hà Nội", 21.03, 105.85),
        new("Hà Tĩnh", 18.32, 105.73),
        new("Hải Phòng", 20.85, 106.50),
        new("Hồ Chí Minh", 10.78, 106.70),
        new("Huế", 16.44, 107.58),
        new("Hưng Yên", 20.66, 106.21),
        new("Khánh Hòa", 11.91, 109.00),
        new("Lai Châu", 22.35, 103.16),
        new("Lâm Đồng", 11.65, 107.91),
        new("Lạng Sơn", 21.85, 106.60),
        new("Lào Cai", 22.18, 104.10),
        new("Nghệ An", 19.25, 104.83),
        new("Ninh Bình", 20.35, 105.97),
        new("Phú Thọ", 21.22, 105.11),
        new("Quảng Ngãi", 14.75, 108.28),
        new("Quảng Ninh", 21.07, 107.39),
        new("Quảng Trị", 17.40, 106.48),
        new("Sơn La", 21.29, 104.02),
        new("Tây Ninh", 11.05, 106.18),
        new("Thái Nguyên", 21.75, 105.87),
        new("Thanh Hóa", 20.03, 105.47),
        new("Tuyên Quang", 22.28, 104.99),
        new("Vĩnh Long", 9.98, 106.27)
    ];

    public static Province? Selected =>
        All.FirstOrDefault(province => province.Name == Preferences.Get(PreferenceKey, ""));

    public static void Select(Province province) => Preferences.Set(PreferenceKey, province.Name);
}
