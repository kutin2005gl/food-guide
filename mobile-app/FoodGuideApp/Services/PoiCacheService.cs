using System.Diagnostics;
using FoodGuideApp.Models;
using Microsoft.Maui.Storage;

namespace FoodGuideApp.Services;

public static class PoiCacheService
{
    private const string CacheFileName = "poi-cache.json";
    private const string CacheUpdatedAtKey = "poi_cache_updated_at";

    private static string CacheFilePath => Path.Combine(FileSystem.AppDataDirectory, CacheFileName);

    // Công dụng: lưu danh sách POI mới nhất vào JSON local để app dùng lại khi mất mạng.
    public static async Task SaveAsync(IReadOnlyCollection<Poi> pois)
    {
        try
        {
            if (await JsonFileCache.SaveAsync(CacheFileName, pois ?? Array.Empty<Poi>()))
                Preferences.Set(CacheUpdatedAtKey, DateTimeOffset.UtcNow.ToString("O"));
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[POI CACHE SAVE ERROR] {ex.Message}");
        }
    }

    // Công dụng: đọc POI đã cache; nếu file lỗi hoặc chưa có thì trả về danh sách rỗng.
    public static async Task<List<Poi>> LoadAsync() =>
        await JsonFileCache.LoadAsync<List<Poi>>(CacheFileName) ?? [];

    // Công dụng: kiểm tra cache POI đang tồn tại để fallback offline nhẹ.
    public static bool HasCache()
        => File.Exists(CacheFilePath);
}
