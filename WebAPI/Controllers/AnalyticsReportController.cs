using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebAPI.Authentication;
using WebAPI.Data;

namespace WebAPI.Controllers;

/// <summary>
/// Báo cáo "Thống kê v2": khách nghe gì, ở đâu, lúc nào. Lượt nghe của quán được cộng dồn vào khu ẩm thực chứa nó
/// (khu = POI không có ParentPoiId). Mọi mốc ngày/giờ tính theo giờ Việt Nam (UTC+7).
/// </summary>
[ApiController]
[Authorize(Roles = DashboardAuthentication.Admin)]
[Route("api/analytics")]
public class AnalyticsReportController : ControllerBase
{
    private static readonly string[] ListenEventTypes = ["poi_listen", "listen", "audio_play", "tts_play", "play_audio"];
    private static readonly TimeSpan VietnamOffset = TimeSpan.FromHours(7);
    private const int PeakWindowHours = 3;
    private const string ReasonUnverified = "Chưa duyệt";
    private const string ReasonMissingTranslation = "Thiếu bản dịch";
    private const string ReasonMissingAudio = "Thiếu audio";
    private const string ReasonNoVisitors = "Chưa có khách ghé";

    private readonly AppDbContext _db;

    public AnalyticsReportController(AppDbContext db)
    {
        _db = db;
    }

    // Công dụng: 4 chỉ số tổng quan kèm so sánh với kỳ liền trước có cùng độ dài.
    [HttpGet("overview")]
    public async Task<IActionResult> GetOverview([FromQuery] string? range)
    {
        if (!TryParseRange(range, out var window)) return BadRequest("range must be 7d, 30d or all.");

        var areaOf = await LoadAreaMapAsync();
        var current = await ComputeStatsAsync(window.FromUtc, window.ToUtc, areaOf);
        Stats? previous = window.PreviousFromUtc is { } from
            ? await ComputeStatsAsync(from, window.PreviousToUtc, areaOf)
            : null;

        return Ok(new
        {
            range = window.Key,
            listens = Kpi(current.Listens, previous?.Listens),
            devices = Kpi(current.Devices, previous?.Devices),
            avgListenSeconds = Kpi(current.AvgSeconds, previous?.AvgSeconds),
            areasHeard = Kpi(current.AreasHeard, previous?.AreasHeard)
        });
    }

    // Công dụng: lượt nghe theo tỉnh (gồm cả tỉnh có khu nhưng 0 lượt nghe), kèm số khu và số quán.
    [HttpGet("by-province")]
    public async Task<IActionResult> GetByProvince([FromQuery] string? range)
    {
        if (!TryParseRange(range, out var window)) return BadRequest("range must be 7d, 30d or all.");

        var pois = await LoadPoisAsync();
        var areas = pois.Values.Where(p => p.ParentPoiId == null).ToList();
        var perArea = await ListenCountsByAreaAsync(window.FromUtc, window.ToUtc, pois);

        var rows = areas
            .GroupBy(a => NormalizeProvince(a.Province), StringComparer.OrdinalIgnoreCase)
            .Select(g => new
            {
                province = g.First().Province?.Trim() ?? "",
                listens = g.Sum(a => perArea.GetValueOrDefault(a.Id)?.Listens ?? 0),
                areas = g.Count(),
                shops = pois.Values.Count(p => p.ParentPoiId != null && g.Any(a => a.Id == p.ParentPoiId)),
                heardAreas = g.Count(a => (perArea.GetValueOrDefault(a.Id)?.Listens ?? 0) > 0)
            })
            .OrderByDescending(r => r.listens)
            .ThenBy(r => r.province, StringComparer.CurrentCulture)
            .ToList();

        return Ok(rows);
    }

    // Công dụng: khu ẩm thực xếp theo lượt nghe giảm dần (đã gồm lượt của quán trong khu).
    [HttpGet("by-area")]
    public async Task<IActionResult> GetByArea(
        [FromQuery] string? range, [FromQuery] string[]? province, [FromQuery] int take = 20)
    {
        if (!TryParseRange(range, out var window)) return BadRequest("range must be 7d, 30d or all.");

        var pois = await LoadPoisAsync();
        var perArea = await ListenCountsByAreaAsync(window.FromUtc, window.ToUtc, pois);
        var perPoi = perArea.Values.SelectMany(a => a.ByPoi).ToDictionary(x => x.Key, x => x.Value);
        var languages = await TranslationLanguagesAsync();

        var rows = FilterAreas(pois, province)
            .Select(area => (Area: area, Agg: perArea.GetValueOrDefault(area.Id)))
            .Where(x => x.Agg is { Listens: > 0 })
            .OrderByDescending(x => x.Agg!.Listens)
            .ThenBy(x => x.Area.Name, StringComparer.CurrentCulture)
            .Take(Math.Clamp(take, 1, 100))
            .Select(x =>
            {
                var shops = pois.Values.Where(p => p.ParentPoiId == x.Area.Id).ToList();
                var top = shops
                    .Select(s => (Shop: s, Count: perPoi.GetValueOrDefault(s.Id)?.Listens ?? 0))
                    .Where(s => s.Count > 0)
                    .OrderByDescending(s => s.Count)
                    .ThenBy(s => s.Shop.Name, StringComparer.CurrentCulture)
                    .Select(s => new { id = s.Shop.Id, name = s.Shop.Name, listens = s.Count })
                    .FirstOrDefault();
                return new
                {
                    id = x.Area.Id,
                    name = x.Area.Name,
                    province = x.Area.Province?.Trim() ?? "",
                    listens = x.Agg!.Listens,
                    avgSeconds = x.Agg.AvgSeconds,
                    shopCount = shops.Count,
                    languageCount = languages.GetValueOrDefault(x.Area.Id)?.Count ?? 0,
                    topShop = top
                };
            })
            .ToList();

        return Ok(rows);
    }

    // Công dụng: 24 cột lượt nghe theo giờ (giờ VN) và khung cao điểm.
    [HttpGet("by-hour")]
    public async Task<IActionResult> GetByHour([FromQuery] string? range, [FromQuery] string[]? province)
    {
        if (!TryParseRange(range, out var window)) return BadRequest("range must be 7d, 30d or all.");

        var query = ListenEvents(window.FromUtc, window.ToUtc);
        if (province is { Length: > 0 })
        {
            var pois = await LoadPoisAsync();
            var ids = FilterAreas(pois, province).Select(a => a.Id)
                .SelectMany(id => pois.Values.Where(p => p.Id == id || p.ParentPoiId == id).Select(p => p.Id))
                .ToList();
            query = query.Where(e => e.PoiId != null && ids.Contains(e.PoiId.Value));
        }

        var times = await query.Select(e => e.CreatedAt).ToListAsync();
        var buckets = new int[24];
        foreach (var time in times) buckets[ToVietnam(time).Hour]++;

        var total = buckets.Sum();
        object? peak = null;
        if (total > 0)
        {
            var start = Enumerable.Range(0, 24 - PeakWindowHours + 1)
                .OrderByDescending(h => buckets.Skip(h).Take(PeakWindowHours).Sum())
                .ThenBy(h => h)
                .First();
            var inside = buckets.Skip(start).Take(PeakWindowHours).Sum();
            var end = start + PeakWindowHours;
            peak = new
            {
                startHour = start,
                endHour = end,
                label = $"{start}h–{end}h",
                listens = inside,
                sharePercent = (int)Math.Round(inside * 100.0 / total)
            };
        }

        return Ok(new
        {
            total,
            hours = buckets.Select((count, hour) => new { hour, listens = count }),
            peak
        });
    }

    // Công dụng: khu chưa có lượt nghe nào, kèm lý do (có thể nhiều lý do).
    [HttpGet("unheard")]
    public async Task<IActionResult> GetUnheard([FromQuery] string? range, [FromQuery] string[]? province)
    {
        if (!TryParseRange(range, out var window)) return BadRequest("range must be 7d, 30d or all.");

        var pois = await LoadPoisAsync();
        var perArea = await ListenCountsByAreaAsync(window.FromUtc, window.ToUtc, pois);
        var required = await _db.SupportedLanguages.AsNoTracking().Select(l => l.Code).ToListAsync();
        var translated = await TranslationLanguagesAsync();
        var audio = (await _db.AudioFiles.AsNoTracking()
                .Select(a => new { a.PoiId, a.Language }).Distinct().ToListAsync())
            .GroupBy(a => a.PoiId)
            .ToDictionary(g => g.Key, g => g.Select(a => a.Language).ToHashSet(StringComparer.OrdinalIgnoreCase));

        var rows = FilterAreas(pois, province)
            .Where(a => (perArea.GetValueOrDefault(a.Id)?.Listens ?? 0) == 0)
            .OrderBy(a => a.Name, StringComparer.CurrentCulture)
            .Select(a =>
            {
                var reasons = new List<string>();
                if (!a.IsVerified) reasons.Add(ReasonUnverified);
                var haveText = translated.GetValueOrDefault(a.Id) ?? [];
                if (required.Any(code => !haveText.Contains(code))) reasons.Add(ReasonMissingTranslation);
                var haveAudio = audio.GetValueOrDefault(a.Id) ?? [];
                if (required.Any(code => !haveAudio.Contains(code))) reasons.Add(ReasonMissingAudio);
                if (reasons.Count == 0) reasons.Add(ReasonNoVisitors);
                return new
                {
                    id = a.Id,
                    name = a.Name,
                    province = a.Province?.Trim() ?? "",
                    reasons
                };
            })
            .ToList();

        return Ok(rows);
    }

    // ---- helpers ----

    private sealed record PoiRow(int Id, int? ParentPoiId, string Name, string? Province, bool IsVerified);

    private sealed record PoiListens(int Listens, int DurationSum, int DurationCount)
    {
        public int AvgSeconds => DurationCount == 0 ? 0 : (int)Math.Round(DurationSum / (double)DurationCount);
    }

    private sealed record AreaListens(int Listens, int DurationSum, int DurationCount, Dictionary<int, PoiListens> ByPoi)
    {
        public int AvgSeconds => DurationCount == 0 ? 0 : (int)Math.Round(DurationSum / (double)DurationCount);
    }

    private sealed record Stats(int Listens, int Devices, int AvgSeconds, int AreasHeard);

    private sealed record RangeWindow(string Key, DateTime? FromUtc, DateTime? ToUtc, DateTime? PreviousFromUtc, DateTime? PreviousToUtc);

    private static bool TryParseRange(string? range, out RangeWindow window)
    {
        var key = string.IsNullOrWhiteSpace(range) ? "30d" : range.Trim().ToLowerInvariant();
        window = new RangeWindow(key, null, null, null, null);
        if (key == "all") return true;

        var days = key switch { "7d" => 7, "30d" => 30, _ => 0 };
        if (days == 0) return false;

        // Ngày hiện tại theo giờ VN, lùi (days-1) ngày; đổi lại về UTC để so với CreatedAt.
        var todayVietnam = (DateTime.UtcNow + VietnamOffset).Date;
        var from = DateTime.SpecifyKind(todayVietnam.AddDays(-(days - 1)) - VietnamOffset, DateTimeKind.Utc);
        window = new RangeWindow(key, from, null, from.AddDays(-days), from);
        return true;
    }

    private static DateTime ToVietnam(DateTime utc) => utc + VietnamOffset;

    private static string NormalizeProvince(string? province) => (province ?? "").Trim();

    private IQueryable<Models.Entities.AnalyticsEvent> ListenEvents(DateTime? from, DateTime? to)
    {
        var query = _db.AnalyticsEvents.AsNoTracking()
            .Where(e => ListenEventTypes.Contains(e.EventType.ToLower()));
        if (from is { } f) query = query.Where(e => e.CreatedAt >= f);
        if (to is { } t) query = query.Where(e => e.CreatedAt < t);
        return query;
    }

    private async Task<Dictionary<int, PoiRow>> LoadPoisAsync() =>
        await _db.Pois.AsNoTracking()
            .Select(p => new PoiRow(p.Id, p.ParentPoiId, p.Name, p.Province, p.IsVerified))
            .ToDictionaryAsync(p => p.Id);

    // PoiId → id khu chứa nó (khu thì chính nó).
    private async Task<Dictionary<int, int>> LoadAreaMapAsync() =>
        await _db.Pois.AsNoTracking().ToDictionaryAsync(p => p.Id, p => p.ParentPoiId ?? p.Id);

    // Công dụng: gom lượt nghe trong SQL theo POI rồi cộng dồn quán → khu trong bộ nhớ (không N+1).
    private async Task<Dictionary<int, AreaListens>> ListenCountsByAreaAsync(
        DateTime? from, DateTime? to, Dictionary<int, PoiRow> pois)
    {
        var rows = await ListenEvents(from, to)
            .Where(e => e.PoiId != null)
            .GroupBy(e => e.PoiId!.Value)
            .Select(g => new
            {
                PoiId = g.Key,
                Listens = g.Count(),
                DurationSum = g.Sum(e => e.DurationSeconds ?? 0),
                DurationCount = g.Count(e => e.DurationSeconds > 0)
            })
            .ToListAsync();

        var result = new Dictionary<int, AreaListens>();
        foreach (var row in rows)
        {
            if (!pois.TryGetValue(row.PoiId, out var poi)) continue;
            var areaId = poi.ParentPoiId ?? poi.Id;
            if (!result.TryGetValue(areaId, out var area))
            {
                area = new AreaListens(0, 0, 0, []);
            }

            area.ByPoi[row.PoiId] = new PoiListens(row.Listens, row.DurationSum, row.DurationCount);
            result[areaId] = area with
            {
                Listens = area.Listens + row.Listens,
                DurationSum = area.DurationSum + row.DurationSum,
                DurationCount = area.DurationCount + row.DurationCount
            };
        }

        return result;
    }

    private async Task<Stats> ComputeStatsAsync(DateTime? from, DateTime? to, Dictionary<int, int> areaOf)
    {
        var listens = ListenEvents(from, to);
        var count = await listens.CountAsync();
        var withDuration = listens.Where(e => e.DurationSeconds > 0);
        var avg = await withDuration.AnyAsync()
            ? (int)Math.Round(await withDuration.AverageAsync(e => (double)e.DurationSeconds!.Value))
            : 0;

        var all = _db.AnalyticsEvents.AsNoTracking().Where(e => e.SessionId != "");
        if (from is { } f) all = all.Where(e => e.CreatedAt >= f);
        if (to is { } t) all = all.Where(e => e.CreatedAt < t);
        var devices = await all.Select(e => e.SessionId).Distinct().CountAsync();

        var heardPoiIds = await listens.Where(e => e.PoiId != null).Select(e => e.PoiId!.Value).Distinct().ToListAsync();
        var areasHeard = heardPoiIds.Where(areaOf.ContainsKey).Select(id => areaOf[id]).Distinct().Count();
        return new Stats(count, devices, avg, areasHeard);
    }

    // Khu thuộc các tỉnh được chọn (so khớp tên tỉnh thô, không phân biệt hoa thường); không chọn = tất cả.
    private static IEnumerable<PoiRow> FilterAreas(Dictionary<int, PoiRow> pois, string[]? province)
    {
        var areas = pois.Values.Where(p => p.ParentPoiId == null);
        if (province is not { Length: > 0 }) return areas;
        var wanted = province.Select(NormalizeProvince).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return areas.Where(a => wanted.Contains(NormalizeProvince(a.Province)));
    }

    private async Task<Dictionary<int, HashSet<string>>> TranslationLanguagesAsync() =>
        (await _db.Translations.AsNoTracking()
            .Select(t => new { t.PoiId, t.Language }).Distinct().ToListAsync())
        .GroupBy(t => t.PoiId)
        .ToDictionary(g => g.Key, g => g.Select(t => t.Language).ToHashSet(StringComparer.OrdinalIgnoreCase));

    // previous == null (range "all") → không có delta.
    private static object Kpi(int value, int? previous)
    {
        if (previous is not { } before) return new { value, previous = (int?)null, changePercent = (int?)null, direction = (string?)null };
        int? percent = before == 0 ? null : (int)Math.Round((value - before) * 100.0 / before);
        var direction = value == before ? "flat" : before == 0 ? "new" : value > before ? "up" : "down";
        return new { value, previous = (int?)before, changePercent = percent, direction = (string?)direction };
    }
}
