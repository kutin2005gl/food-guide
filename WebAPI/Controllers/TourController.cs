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
    public async Task<IActionResult> GetAll([FromQuery] string? lang, CancellationToken cancellationToken)
    {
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

        return Ok(await ProjectTours(activeTours, language, User.CanViewUnverifiedPois()).ToListAsync(cancellationToken));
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

        if (!await AllPoisExist(dto.PoiIds))
        {
            return BadRequest("Tour chứa POI không tồn tại.");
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
        if (!await AllPoisExist(poiIds))
        {
            return BadRequest("Tour chứa POI không tồn tại.");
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

    private async Task<bool> AllPoisExist(IEnumerable<int> poiIds)
    {
        var distinctIds = poiIds.Distinct().ToArray();
        return distinctIds.Length == 0 ||
            await _db.Pois.CountAsync(poi => distinctIds.Contains(poi.Id)) == distinctIds.Length;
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
