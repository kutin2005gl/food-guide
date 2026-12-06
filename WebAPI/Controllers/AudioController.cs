using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebAPI.Data;
using WebAPI.Services.Interfaces;

namespace WebAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AudioController(AppDbContext db, IAudioCacheService audioCache) : ControllerBase
{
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
