using Microsoft.EntityFrameworkCore;
using WebAPI.Models.Entities;

namespace WebAPI.Data;

public static class VinhKhanhSeeder
{
    private const string TourName = "Food Tour Vĩnh Khánh – Từ đầu phố đến cuối phố";
    private const string TourDescription = "Đi bộ khoảng 740 m qua bảy quán trên phố ẩm thực Vĩnh Khánh, Quận 4.";

    private const string AreaName = "Phố ẩm thực Vĩnh Khánh";

    // The initial migration inserts these rows. Reuse their IDs on fresh installs only.
    private static readonly string[] DemoNames = ["Quán Phở Bà Dậu", "Bánh Mì Hùng", "Chè Bà Ba"];
    private static readonly string[] Languages = ["vi", "en", "zh", "ja", "ko", "fr"];

    internal static void SeedNewDatabase(AppDbContext db)
    {
        using var transaction = db.Database.BeginTransaction();
        StageUpsert(db, replaceInitialDemo: true);
        db.SaveChanges();
        transaction.Commit();
    }

    public static void StageUpsert(AppDbContext db) => StageUpsert(db, replaceInitialDemo: false);

    private static void StageUpsert(AppDbContext db, bool replaceInitialDemo)
    {
        var names = VinhKhanhContent.Stops.Select(stop => stop.Name).ToArray();
        var lookupNames = replaceInitialDemo ? names.Concat(DemoNames).ToArray() : names;
        var existingPois = db.Pois.Where(poi => lookupNames.Contains(poi.Name))
            .Include(poi => poi.Translations).ToDictionary(poi => poi.Name, StringComparer.Ordinal);
        // The area is created by the data import, never here: link the shops only when it already exists.
        var area = db.Pois.FirstOrDefault(poi => poi.Name == AreaName && poi.IsActive && poi.ParentPoiId == null);
        var tour = db.Tours.Include(item => item.TourPois).ThenInclude(stop => stop.Poi)
            .SingleOrDefault(item => item.Name == TourName);
        if (tour is null)
        {
            tour = new Tour { Name = TourName, CreatedAt = DateTime.UtcNow };
            db.Tours.Add(tour);
        }

        tour.Description = TourDescription;
        var extraStops = tour.TourPois.Where(stop => stop.Poi is null || !names.Contains(stop.Poi.Name))
            .OrderBy(stop => stop.Order).ThenBy(stop => stop.Id).ToArray();

        for (var index = 0; index < VinhKhanhContent.Stops.Length; index++)
        {
            var data = VinhKhanhContent.Stops[index];
            var poi = existingPois.GetValueOrDefault(data.Name);
            if (poi is null && replaceInitialDemo && index < DemoNames.Length)
                poi = existingPois.GetValueOrDefault(DemoNames[index]);
            if (poi is null)
            {
                poi = new Poi { CreatedAt = DateTime.UtcNow };
                db.Pois.Add(poi);
            }

            poi.Name = data.Name;
            poi.Description = $"{data.Address}. {data.Description}";
            poi.Latitude = data.Latitude;
            poi.Longitude = data.Longitude;
            poi.RadiusMeters = data.RadiusMeters;
            if (area is not null && poi.ParentPoiId is null && poi != area)
            {
                poi.ParentPoi = area;
                poi.Province = area.Province;
            }

            foreach (var (language, narration) in Languages.Zip(data.Narrations))
            {
                var translation = poi.Translations.SingleOrDefault(item => item.Language == language);
                if (translation is null)
                {
                    translation = new Translation { Language = language };
                    poi.Translations.Add(translation);
                }

                translation.Text = narration;
            }

            var stop = tour.TourPois.SingleOrDefault(item => item.Poi == poi);
            if (stop is null)
            {
                stop = new TourPoi { Poi = poi };
                tour.TourPois.Add(stop);
            }

            stop.Order = index + 1;
        }

        for (var index = 0; index < extraStops.Length; index++)
            extraStops[index].Order = VinhKhanhContent.Stops.Length + index + 1;
    }
}
