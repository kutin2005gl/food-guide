using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebAPI.Authentication;
using Microsoft.EntityFrameworkCore;
using WebAPI.Data;

namespace WebAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class TtsController : ControllerBase
    {
        private readonly AppDbContext _db;

        private readonly IPoiAccess _access;

        public TtsController(AppDbContext db, IPoiAccess access)
        {
            _db = db;
            _access = access;
        }

        [HttpPost("generate")]
        [Authorize(Roles = DashboardAuthentication.PoiEditors)]
        public async Task<IActionResult> Generate([FromBody] TtsRequest request)
        {
            // 1. Kiểm tra dữ liệu đầu vào cơ bản
            if (request.PoiId <= 0)
            {
                return BadRequest(new { message = "PoiId không hợp lệ.", audioUrl = (string?)null });
            }

            if (string.IsNullOrWhiteSpace(request.Text))
            {
                return BadRequest(new { message = "Nội dung thuyết minh không được rỗng.", audioUrl = (string?)null });
            }

            if (string.IsNullOrWhiteSpace(request.Language))
            {
                return BadRequest(new { message = "Language không được rỗng.", audioUrl = (string?)null });
            }

            if (!await _access.CanManageAsync(User, request.PoiId, HttpContext.RequestAborted)) return Forbid();

            // 2. Kiểm tra POI có tồn tại trong DB không
            var poiExists = await _db.Pois.AnyAsync(p => p.Id == request.PoiId);
            if (!poiExists)
            {
                return NotFound(new { message = $"Không tìm thấy địa điểm (POI) có ID #{request.PoiId}.", audioUrl = (string?)null });
            }

            // 3. Chuẩn hóa ngôn ngữ và kiểm tra cấu hình
            var language = request.Language.Trim().ToLowerInvariant();
            var languageConfigured = await _db.SupportedLanguages.AnyAsync(l => l.Code == language);
            if (!languageConfigured)
            {
                return BadRequest(new { message = $"Ngôn ngữ '{request.Language}' chưa được hệ thống hỗ trợ.", audioUrl = (string?)null });
            }

            try
            {
                // Nội dung trên dashboard có thể cũ nếu bản dịch đã được chỉnh sửa ở nơi khác.
                await _db.InsertTranslationIfMissingAsync(request.PoiId, language, request.Text);

                return Ok(new
                {
                    message = $"Đã đồng bộ nội dung tiếng {language.ToUpper()}. App mobile sẽ đọc bản dịch mới nhất.",
                    audioUrl = (string?)null
                });
            }
            catch (Exception ex)
            {
                // Xử lý lỗi nếu database có vấn đề (khóa ngoại, mất kết nối...)
                return StatusCode(500, new { message = $"Lỗi hệ thống khi lưu database: {ex.Message}" });
            }
        }
    }

    // Class đại diện cho dữ liệu gửi lên từ Blazor
    public record TtsRequest(int PoiId, string Text, string Language);
}
