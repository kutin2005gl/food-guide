using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebAPI.Authentication;
using Microsoft.EntityFrameworkCore;
using WebAPI.Data;
using WebAPI.Models.Entities;
using WebAPI.Services;

namespace WebAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TranslationController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly TranslateService _translator;
    private readonly ILogger<TranslationController> _logger;

    private readonly IPoiAccess _access;

    public TranslationController(AppDbContext db, TranslateService translator, ILogger<TranslationController> logger, IPoiAccess access)
    {
        _access = access;
        _db = db;
        _translator = translator;
        _logger = logger;
    }

    [HttpGet("{poiId}")]
    [AllowAnonymous]
    public async Task<IActionResult> GetByPoi(int poiId)
    {
        var canViewUnverified = User.CanViewUnverifiedPois();
        var translations = await _db.Translations
            .Where(t => t.PoiId == poiId && (t.Poi!.IsVerified || canViewUnverified))
            .ToListAsync();

        // Kiểm tra file thực tế trên server để trả về trạng thái HasAudio chính xác
        var result = translations.Select(t => new {
            t.Id,
            t.PoiId,
            t.Language,
            t.Text,
            HasAudio = System.IO.File.Exists(Path.Combine("wwwroot/audio", $"tts_{poiId}_{t.Language}.mp3"))
        });

        return Ok(result);
    }

    [HttpGet("stats")]
    [Authorize(Roles = DashboardAuthentication.Admin)]
    public async Task<IActionResult> GetStats()
    {
        // 1. Lấy tất cả bản dịch ra memory trước
        var allTranslations = await _db.Translations.ToListAsync();

        // 2. Lấy tổng số POI hiện có để tính mẫu số (tổng số cần có)
        var totalPois = await _db.Pois.CountAsync();

        // 3. Nhóm và đếm những bản ghi THỰC SỰ có file audio
        var byLanguage = allTranslations
            .GroupBy(t => t.Language)
            .Select(g => new {
                Language = g.Key,
                // Chỉ đếm những POI đã có file vật lý trên server
                Count = g.Count(t => System.IO.File.Exists(Path.Combine("wwwroot/audio", $"tts_{t.PoiId}_{t.Language}.mp3"))),
                TotalRequired = totalPois // Gửi thêm tổng số POI để Frontend tính %
            })
            .ToList();

        return Ok(new
        {
            TotalCompleted = byLanguage.Sum(x => x.Count),
            ByLanguage = byLanguage
        });
    }

    [HttpPost]
    [Authorize(Roles = DashboardAuthentication.PoiEditors)]
    public async Task<IActionResult> Save([FromBody] TranslationDto dto)
    {
        if (!await _access.CanManageAsync(User, dto.PoiId, HttpContext.RequestAborted)) return Forbid();

        dto = dto with { Language = NormalizeLanguage(dto.Language) };
        var refreshExisting = dto.Language == "vi";
        var (source, existingTranslations) = await SaveSourceAsync(dto);

        // Translate = false: chỉ lưu bản nguồn, để người soạn bấm "Dịch lại" khi sẵn sàng.
        if (!dto.Translate)
            return Ok(new { message = "Đã lưu bản gốc. Bấm “Dịch lại” để cập nhật các ngôn ngữ còn lại." });

        var supportedLanguages = await _db.SupportedLanguages.Select(l => l.Code).ToListAsync();
        var targetLanguages = supportedLanguages
            .Select(NormalizeLanguage)
            .Where(language => language != dto.Language && (refreshExisting || !existingTranslations.ContainsKey(language)))
            .Distinct()
            .ToList();

        var translatedCount = 0;
        var failedCount = 0;
        var skippedCount = 0;
        foreach (var language in targetLanguages)
        {
            try
            {
                var (text, succeeded) = await _translator.TranslateAsync(dto.Text, dto.Language, language);
                existingTranslations.TryGetValue(language, out var previous);

                // Giữ nội dung dự phòng cho ngôn ngữ còn thiếu khi dịch vụ dịch gặp lỗi.
                var saved = (succeeded || previous == null) &&
                    await SaveAutomaticTranslationAsync(source, previous, language, text);

                if (!succeeded)
                    failedCount++;
                else if (saved)
                    translatedCount++;
                else
                    skippedCount++;
            }
            catch (Exception ex)
            {
                failedCount++;
                _logger.LogWarning(ex, "Translation failed for language {LanguageCode}", language);
            }
        }

        var message = refreshExisting
            ? "Đã lưu bản gốc tiếng Việt."
            : "Đã lưu nội dung. Hệ thống chỉ tự dịch các ngôn ngữ chưa có bản dịch.";
        if (translatedCount > 0)
            message += $" Đã tự dịch {translatedCount} ngôn ngữ.";
        if (failedCount > 0)
            message += $" Không thể tự dịch {failedCount} ngôn ngữ.";
        if (skippedCount > 0)
            message += $" Đã bỏ qua {skippedCount} ngôn ngữ do nội dung thay đổi trong lúc dịch.";
        return Ok(new { message });
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = DashboardAuthentication.PoiEditors)]
    public async Task<IActionResult> Delete(int id)
    {
        var t = await _db.Translations.FindAsync(id);
        if (t == null) return NotFound();
        if (!await _access.CanManageAsync(User, t.PoiId, HttpContext.RequestAborted)) return Forbid();
        _db.Translations.Remove(t);
        await _db.SaveChangesAsync();
        return Ok();
    }

    private async Task<(Translation Source, Dictionary<string, Translation> Existing)> SaveSourceAsync(TranslationDto dto)
    {
        // Chụp trạng thái các bản dịch trong cùng giao dịch với thao tác lưu bản nguồn.
        await using var transaction = await _db.Database.BeginTransactionAsync();
        var translations = await _db.Translations
            .Where(t => t.PoiId == dto.PoiId)
            .OrderBy(t => t.Id)
            .ToListAsync();
        var existing = translations.GroupBy(t => NormalizeLanguage(t.Language))
            .ToDictionary(group => group.Key, group => group.FirstOrDefault(t => t.Language == group.Key) ?? group.First());

        if (!existing.TryGetValue(dto.Language, out var source))
        {
            source = new Translation { PoiId = dto.PoiId };
            _db.Translations.Add(source);
        }

        source.Language = dto.Language;
        source.Text = dto.Text;
        await _db.SaveChangesAsync();
        await transaction.CommitAsync();
        return (source, existing);
    }

    private async Task<bool> SaveAutomaticTranslationAsync(Translation source, Translation? previous, string language, string text)
    {
        if (source.Language != "vi")
            return await _db.InsertTranslationIfMissingAsync(source.PoiId, language, text) > 0;

        // Kiểm tra bản nguồn và ghi bản dịch trong cùng giao dịch.
        await using var transaction = await _db.Database.BeginTransactionAsync();
        if (!await _db.Translations.AnyAsync(t => t.Id == source.Id && t.Text == source.Text))
            return false;

        var saved = previous == null
            ? await _db.InsertTranslationIfMissingAsync(source.PoiId, language, text)
            : await _db.Translations
                .Where(t => t.Id == previous.Id && t.Text == previous.Text)
                .ExecuteUpdateAsync(update => update.SetProperty(t => t.Text, text));

        await transaction.CommitAsync();
        return saved > 0;
    }

    private static string NormalizeLanguage(string language) => language.Trim().ToLowerInvariant();
}

public record TranslationDto(int PoiId, string Language, string Text, bool Translate = true);
