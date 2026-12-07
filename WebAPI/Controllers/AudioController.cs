using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebAPI.Authentication;
using WebAPI.Data;
using WebAPI.Services.Interfaces;

namespace WebAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AudioController(AppDbContext db, IAudioCacheService audioCache) : ControllerBase
{
    private const int MaxStatusPois = 500;

    /// <summary>Read-only cache state of the server MP3 per POI and language. Never generates audio or calls the TTS provider.</summary>
    [HttpGet("status")]
    [Authorize(Roles = DashboardAuthentication.PoiEditors)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Status([FromQuery] string? poiIds, CancellationToken cancellationToken)
    {
        var ids = new HashSet<int>();
        foreach (var part in (poiIds ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (!int.TryParse(part, out var id) || id <= 0)
                return BadRequest(new { message = "poiIds không hợp lệ." });
            ids.Add(id);
            if (ids.Count > MaxStatusPois)
                return BadRequest(new { message = $"Tối đa {MaxStatusPois} điểm mỗi lần." });
        }

        if (ids.Count == 0)
            return Ok(Array.Empty<object>());

        var query = db.Translations.AsNoTracking().Where(t => ids.Contains(t.PoiId));
        // Staff: chỉ phạm vi được giao (khu + các quán của khu, hoặc đúng một quán); POI ngoài phạm vi bị bỏ qua.
        if (!User.IsInRole(DashboardAuthentication.Admin))
        {
            if (User.AssignedPoiId() is not int scope)
                return Ok(Array.Empty<object>());
            query = query.Where(t => t.PoiId == scope || t.Poi!.ParentPoiId == scope);
        }

        var rows = await query.OrderBy(t => t.Id)
            .Select(t => new { t.PoiId, t.Language, t.Text })
            .ToListAsync(cancellationToken);

        // Same rule as Get: the first translation (lowest Id) per POI and language.
        var result = rows
            .Where(r => !string.IsNullOrWhiteSpace(r.Text))
            .GroupBy(r => (r.PoiId, Language: r.Language.Trim().ToLowerInvariant()))
            .Select(g => new
            {
                poiId = g.Key.PoiId,
                language = g.Key.Language,
                state = ToWire(audioCache.GetState(g.First().Text, g.Key.Language))
            })
            .OrderBy(r => r.poiId).ThenBy(r => r.language)
            .ToList();
        return Ok(result);
    }

    private static string ToWire(AudioCacheState state) => state switch
    {
        AudioCacheState.Cached => "cached",
        AudioCacheState.NotCached => "notCached",
        AudioCacheState.TooLong => "tooLong",
        _ => "notConfigured"
    };

    [HttpGet("{poiId:int}/{language}")]
    [AllowAnonymous]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Get(int poiId, string language, CancellationToken cancellationToken)
    {
        var normalizedLanguage = language.Trim().ToLowerInvariant();
        var text = await db.Translations
            .Where(t => t.PoiId == poiId && t.Language == normalizedLanguage && t.Poi!.IsActive && t.Poi.IsVerified)
            .OrderBy(t => t.Id)
            .Select(t => t.Text)
            .FirstOrDefaultAsync(cancellationToken);

        if (string.IsNullOrWhiteSpace(text))
            return NotFound(new { message = "Không tìm thấy bài thuyết minh cho địa điểm và ngôn ngữ này." });

        var audio = await audioCache.GetOrCreateAsync(text, normalizedLanguage, cancellationToken);
        if (audio is null)
            return StatusCode(503, new { message = "Dịch vụ tạo âm thanh tạm thời không khả dụng." });

        return PhysicalFile(audio.FilePath, "audio/mpeg", enableRangeProcessing: true);
    }
}
