using System.Globalization;
using FoodGuide.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebAPI.Authentication;
using Microsoft.EntityFrameworkCore;
using WebAPI.Data;
using WebAPI.Models;
using WebAPI.Models.Entities;
using WebAPI.Services;

namespace WebAPI.Controllers;

[ApiController]
[Authorize(Roles = DashboardAuthentication.Admin)]
[Route("api/[controller]")]
public class TourController(AppDbContext db, TourTranslationService translationService, TourBackfillThrottle backfillThrottle) : ControllerBase
{
    private const double NearDistanceMeters = 25_000;
    private const double RegionDistanceMeters = 150_000;
    private readonly AppDbContext _db = db;

    private static IQueryable<TourResponseDto> ProjectTours(IQueryable<Tour> tours, string language, bool canViewUnverified) =>
        tours.Select(t => new TourResponseDto(
            t.Id,
            t.Translations.Where(x => x.Language == language && x.Name != "").Select(x => x.Name).FirstOrDefault() ?? t.Name,
            t.Translations.Where(x => x.Language == language && x.Description != "").Select(x => x.Description).FirstOrDefault() ?? t.Description,
            t.IsActive,
            t.TourPois
                .Where(tp => tp.Poi!.IsVerified || canViewUnverified)
                .OrderBy(tp => tp.Order)
                .Select(tp => new TourStopResponseDto(tp.Order, tp.PoiId, tp.Poi!.Name))
                .ToList())
        {
            SourceName = language == "vi" ? null : t.Name,
            SourceDescription = language == "vi" ? null : t.Description
        });

    // Công dụng: lấy danh sách tour đang hoạt động kèm thứ tự POI để WebAdmin hiển thị.
    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> GetAll([FromQuery] string? lang, [FromQuery] string? lat, [FromQuery] string? lng,
        CancellationToken cancellationToken)
    {
        var hasLocation = Request.Query.ContainsKey("lat") || Request.Query.ContainsKey("lng");
        double latitude = 0, longitude = 0;
        if (hasLocation &&
            (!double.TryParse(lat, NumberStyles.Float, CultureInfo.InvariantCulture, out latitude) ||
             !double.TryParse(lng, NumberStyles.Float, CultureInfo.InvariantCulture, out longitude) ||
             !HasValidCoordinates(latitude, longitude)))
        {
            return BadRequest("Vui lòng cung cấp cả vĩ độ từ -90 đến 90 và kinh độ từ -180 đến 180.");
        }

        var language = await GetLanguageAsync(lang, cancellationToken);
        var activeTours = _db.Tours.AsNoTracking().Where(t => t.IsActive);
        if (language != "vi")
        {
            using var backfill = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            backfill.CancelAfter(TimeSpan.FromSeconds(6));
            try
            {
                var missing = await activeTours.Where(t => !t.Translations.Any(x => x.Language == language &&
                    x.Name != "" && (t.Description.Trim() == "" || x.Description != ""))).ToListAsync(backfill.Token);
                foreach (var tour in missing)
                {
                    if (backfillThrottle.TryStart(tour.Id, language))
                        await translationService.RefreshAsync(tour, [language], false, false, backfill.Token);
                }
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                // The Vietnamese source is available while missing translations are retried on later requests.
            }
        }

        var canViewUnverified = User.CanViewUnverifiedPois();
        var tours = await ProjectTours(activeTours, language, canViewUnverified).ToListAsync(cancellationToken);
        if (!hasLocation || tours.Count == 0)
            return Ok(tours);

        var stops = await _db.TourPois.AsNoTracking()
            .Where(stop => stop.Tour!.IsActive && stop.Poi!.IsActive &&
                (stop.Poi.IsVerified || canViewUnverified))
            .Select(stop => new { stop.TourId, stop.Poi!.Latitude, stop.Poi.Longitude })
            .ToListAsync(cancellationToken);
        var distances = stops
            .Where(stop => HasValidCoordinates(stop.Latitude, stop.Longitude) &&
                (stop.Latitude != 0 || stop.Longitude != 0))
            .GroupBy(stop => stop.TourId)
            .ToDictionary(group => group.Key, group => group.Min(stop =>
                HaversineMeters(latitude, longitude, stop.Latitude, stop.Longitude)));

        var ranked = tours.Select(tour =>
        {
            double? distance = distances.TryGetValue(tour.Id, out var meters) ? meters : null;
            return tour with
            {
                DistanceMeters = distance,
                DistanceGroup = distance switch
                {
                    <= NearDistanceMeters => "near",
                    <= RegionDistanceMeters => "region",
                    _ => "far"
                }
            };
        }).OrderBy(tour => tour.DistanceMeters ?? double.PositiveInfinity).ToList();

        return Ok(ranked);
    }

    private static bool HasValidCoordinates(double latitude, double longitude) =>
        latitude is >= -90 and <= 90 && longitude is >= -180 and <= 180;

    private static double HaversineMeters(double latitude, double longitude, double stopLatitude, double stopLongitude)
    {
        const double earthRadiusMeters = 6_371_000;
        const double radiansPerDegree = Math.PI / 180;
        var sinHalfLatitude = Math.Sin((stopLatitude - latitude) * radiansPerDegree / 2);
        var sinHalfLongitude = Math.Sin((stopLongitude - longitude) * radiansPerDegree / 2);
        var haversine = sinHalfLatitude * sinHalfLatitude + sinHalfLongitude * sinHalfLongitude *
            Math.Cos(latitude * radiansPerDegree) * Math.Cos(stopLatitude * radiansPerDegree);
        return 2 * earthRadiusMeters * Math.Asin(Math.Sqrt(Math.Clamp(haversine, 0, 1)));
    }

    // Công dụng: tạo tour mới và lưu danh sách POI theo thứ tự người quản trị chọn.
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] TourDto dto, [FromQuery] string? lang, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(dto.Name))
        {
            return BadRequest("Tên tour không được rỗng.");
        }

        if (dto.PoiIds is null)
        {
            return BadRequest("Danh sách POI không được để trống.");
        }

        var stopError = await ValidateStopsAsync(dto.PoiIds, cancellationToken);
        if (stopError != null)
        {
            return BadRequest(stopError);
        }

        var tour = new Tour
        {
            Name = dto.Name,
            Description = dto.Description,
            IsActive = true,
            CreatedAt = new DateTime(2024, 1, 1)
        };

        // Thêm các POI vào tour theo thứ tự
        for (int i = 0; i < dto.PoiIds.Count; i++)
        {
            tour.TourPois.Add(new TourPoi
            {
                PoiId = dto.PoiIds[i],
                Order = i + 1
            });
        }

        _db.Tours.Add(tour);
        await _db.SaveChangesAsync();
        return await TranslateAndRespondAsync(tour, lang, false, false, cancellationToken);
    }

    // Công dụng: cập nhật thông tin tour và thay lại lộ trình POI theo thứ tự mới.
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, [FromBody] TourDto dto, [FromQuery] string? lang, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(dto.Name))
        {
            return BadRequest("Tên tour không được rỗng.");
        }

        if (dto.PoiIds == null || !dto.PoiIds.Any())
        {
            return BadRequest("Tour cần ít nhất một POI.");
        }

        var tour = await _db.Tours
            .Include(t => t.TourPois)
            .FirstOrDefaultAsync(t => t.Id == id && t.IsActive);

        if (tour == null) return NotFound();

        var poiIds = dto.PoiIds.Distinct().ToList();
        var stopError = await ValidateStopsAsync(poiIds, cancellationToken);
        if (stopError != null)
        {
            return BadRequest(stopError);
        }

        var name = dto.Name.Trim();
        var description = dto.Description?.Trim() ?? "";
        var refreshName = dto.Retranslate || tour.Name != name;
        var refreshDescription = dto.Retranslate || tour.Description != description;
        tour.Name = name;
        tour.Description = description;

        _db.TourPois.RemoveRange(tour.TourPois);

        for (int i = 0; i < poiIds.Count; i++)
        {
            _db.TourPois.Add(new TourPoi
            {
                TourId = tour.Id,
                PoiId = poiIds[i],
                Order = i + 1
            });
        }

        await _db.SaveChangesAsync();
        return await TranslateAndRespondAsync(tour, lang, refreshName, refreshDescription, cancellationToken);
    }

    [HttpGet("{id:int}/translations")]
    public async Task<IActionResult> GetTranslations(int id, CancellationToken cancellationToken)
    {
        if (!await _db.Tours.AnyAsync(t => t.Id == id && t.IsActive, cancellationToken))
            return NotFound();

        var translations = await _db.TourTranslations.Where(t => t.TourId == id)
            .OrderBy(t => t.Language)
            .Select(t => new TourTranslationDto(t.Language, t.Name, t.Description))
            .ToListAsync(cancellationToken);
        return Ok(translations);
    }

    [HttpPut("{id:int}/translations/{language}")]
    public async Task<IActionResult> SaveTranslation(int id, string language, [FromBody] TourTranslationEditDto dto,
        CancellationToken cancellationToken)
    {
        language = await GetLanguageAsync(language, cancellationToken);
        if (language == "vi")
            return BadRequest("Ngôn ngữ bản dịch không hợp lệ. Hãy sửa tiếng Việt trong thông tin tour.");

        var name = dto.Name.Trim();
        var description = dto.Description.Trim();
        if (name.Length == 0 && description.Length == 0)
            return BadRequest("Vui lòng nhập tên hoặc mô tả cho bản dịch.");

        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
        if (!await _db.Tours.AnyAsync(t => t.Id == id && t.IsActive, cancellationToken))
            return NotFound();

        var translation = await _db.TourTranslations.FindAsync([id, language], cancellationToken);
        if (translation is null)
        {
            translation = new TourTranslation { TourId = id, Language = language };
            _db.TourTranslations.Add(translation);
        }

        translation.Name = name;
        translation.Description = description;
        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Ok(new TourTranslationDto(language, name, description));
    }

    // Công dụng: xóa mềm tour khỏi danh sách đang hoạt động.
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var tour = await _db.Tours.FindAsync(id);
        if (tour == null) return NotFound();

        tour.IsActive = false;
        await _db.SaveChangesAsync();
        return Ok();
    }

    // Công dụng: kiểm tra các điểm dừng khi lưu tour: tồn tại, đang hoạt động và cùng một tỉnh/thành.
    // Quán lấy tỉnh của khu chứa nó. Tour cũ đã lưu trước luật này vẫn đọc bình thường; luật chỉ áp khi lưu.
    private async Task<string?> ValidateStopsAsync(IEnumerable<int> poiIds, CancellationToken cancellationToken)
    {
        var distinctIds = poiIds.Distinct().ToArray();
        if (distinctIds.Length == 0)
        {
            return null;
        }

        var stops = await _db.Pois.AsNoTracking()
            .Where(poi => distinctIds.Contains(poi.Id))
            .Select(poi => new
            {
                poi.Id,
                poi.Name,
                poi.IsActive,
                poi.Province,
                ParentProvince = poi.ParentPoi != null ? poi.ParentPoi.Province : null
            })
            .ToListAsync(cancellationToken);
        if (stops.Count != distinctIds.Length)
        {
            return "Tour chứa POI không tồn tại.";
        }

        var inactive = stops.Where(stop => !stop.IsActive).Select(stop => stop.Name).ToList();
        if (inactive.Count > 0)
        {
            return $"Tour chứa điểm đã ngừng hoạt động: {string.Join(", ", inactive)}.";
        }

        var provinces = distinctIds
            .Select(id => stops.First(stop => stop.Id == id))
            .Select(stop => string.IsNullOrWhiteSpace(stop.ParentProvince) ? stop.Province : stop.ParentProvince)
            .GroupBy(RegionCatalog.ComparisonKey)
            .Select(group => group.Select(name => name?.Trim()).FirstOrDefault(name => !string.IsNullOrEmpty(name)) ?? "Chưa rõ tỉnh")
            .ToList();
        return provinces.Count > 1
            ? $"Tour chỉ gồm điểm trong cùng một tỉnh/thành. Đang có: {string.Join(", ", provinces)}."
            : null;
    }

    private async Task<string> GetLanguageAsync(string? lang, CancellationToken cancellationToken)
    {
        var language = TourTranslationService.NormalizeLanguage(lang);
        if (language is "" or "vi")
            return "vi";

        var supported = await translationService.GetTargetLanguagesAsync(cancellationToken);
        return supported.Contains(language) ? language : "vi";
    }

    private async Task<IActionResult> TranslateAndRespondAsync(Tour tour, string? lang, bool refreshName,
        bool refreshDescription, CancellationToken cancellationToken)
    {
        var targets = await translationService.GetTargetLanguagesAsync(cancellationToken);
        await translationService.RefreshAsync(tour, targets, refreshName, refreshDescription, cancellationToken);

        var requested = TourTranslationService.NormalizeLanguage(lang);
        var language = targets.Contains(requested) ? requested : "vi";
        return Ok(await ProjectTours(_db.Tours.Where(t => t.Id == tour.Id), language, canViewUnverified: true)
            .SingleAsync(cancellationToken));
    }
}

public record TourDto(string Name, string Description, List<int> PoiIds, bool Retranslate = false);

public record TourTranslationEditDto(string Name, string Description);
