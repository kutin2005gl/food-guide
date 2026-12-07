using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebAPI.Authentication;
using WebAPI.Services;
using WebAPI.Services.Interfaces;

namespace WebAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AudioQueueController(IAudioCacheService audioCache, IPoiAccess access) : ControllerBase
{
    [HttpPost("enqueue")]
    [Authorize(Roles = DashboardAuthentication.PoiEditors)]
    public async Task<IActionResult> Enqueue(
        [FromBody] AudioQueueRequest body,
        CancellationToken cancellationToken)
    {
        if (body == null || string.IsNullOrWhiteSpace(body.Text))
            return BadRequest(new { message = "Text không được rỗng." });

        if (body.PoiId <= 0)
            return BadRequest(new { message = "PoiId không hợp lệ." });

        if (!await access.CanManageAsync(User, body.PoiId, cancellationToken)) return Forbid();

        var audio = await audioCache.GetOrCreateAsync(body.Text, body.Language ?? "vi", cancellationToken);

        if (audio is null)
        {
            return StatusCode(503, new
            {
                message = "Dịch vụ tạo âm thanh tạm thời không khả dụng.",
                audioKey = (string?)null,
                pending = audioCache.PendingCount,
            });
        }

        return Ok(new
        {
            message = "Xử lý audio thành công.",
            audioKey = audio.Key,
            pending = audioCache.PendingCount,
        });
    }

    [HttpGet("status")]
    [Authorize(Roles = DashboardAuthentication.Admin)]
    public IActionResult Status()
    {
        return Ok(new { pending = audioCache.PendingCount });
    }
}

public record AudioQueueRequest(
    string? UserId,
    int PoiId,
    [StringLength(AudioCacheService.MaxNarrationCharacters)] string Text,
    string? Language,
    int Priority = 1
);
