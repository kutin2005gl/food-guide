using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using WebAPI.Authentication;
using Microsoft.EntityFrameworkCore;
using WebAPI.Data;
using WebAPI.Models.Entities;

namespace WebAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PoiController : ControllerBase
{
    private const double DefaultRadiusMeters = 30;
    private const string LatitudeError = "Vĩ độ phải nằm trong khoảng -90 đến 90.";
    private const string LongitudeError = "Kinh độ phải nằm trong khoảng -180 đến 180.";
    private const string RadiusError = "Bán kính không được là số âm.";
    private const double NearRadiusPaddingMeters = 50;
    // The app picks, among the POIs whose radius the visitor is inside, the highest Priority first.
    // A shop (or a standalone POI) outranks the area that contains it, so standing at a shop plays the shop.
    private const int AreaPoiPriority = 1;
    private const int DefaultPoiPriority = 2;
    private const long MaxPoiImageBytes = 2 * 1024 * 1024;

    private readonly AppDbContext _db;
    private readonly IWebHostEnvironment _env;

    private readonly IPoiAccess _access;

    public PoiController(AppDbContext db, IWebHostEnvironment env, IPoiAccess access)
    {
        _db = db;
        _env = env;
        _access = access;
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> GetAll()
    {
        var baseUrl = $"{Request.Scheme}://{Request.Host}";
        var canViewUnverified = User.CanViewUnverifiedPois();
        var query = _db.Pois
            .AsNoTracking()
            .Include(p => p.Translations)
            .Where(p => p.IsActive && (p.IsVerified || canViewUnverified));
        // Staff chỉ thấy phạm vi được giao: cả khu (khu + các quán) hoặc đúng một quán.
        if (User.IsInRole(DashboardAuthentication.Staff))
        {
            var scope = User.AssignedPoiId();
            query = query.Where(p => p.Id == scope || p.ParentPoiId == scope);
        }

        var poiEntities = await query.ToListAsync();
        var hierarchy = await LoadHierarchyAsync(canViewUnverified);
        var pois = poiEntities.Select(p => ToPoiDto(p, baseUrl, hierarchy)).ToList();

        return Ok(pois);
    }

    [HttpGet("{id}")]
    [AllowAnonymous]
    public async Task<IActionResult> GetById(int id)
    {
        var baseUrl = $"{Request.Scheme}://{Request.Host}";
        var canViewUnverified = User.CanViewUnverifiedPois();
        var poi = await _db.Pois
            .AsNoTracking()
            .Include(p => p.Translations)
            .FirstOrDefaultAsync(p => p.Id == id && (p.IsVerified || canViewUnverified));

        if (poi == null) return NotFound();
        return Ok(ToPoiDto(poi, baseUrl, await LoadHierarchyAsync(canViewUnverified)));
    }

    // Công dụng: gom số quán đang hoạt động của từng khu và tên khu cha để điền vào PoiDto.
    private async Task<PoiHierarchy> LoadHierarchyAsync(bool includeUnverified)
    {
        var childCounts = await _db.Pois.AsNoTracking()
            .Where(p => p.ParentPoiId != null && p.IsActive && (p.IsVerified || includeUnverified))
            .GroupBy(p => p.ParentPoiId!.Value)
            .Select(g => new { ParentId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.ParentId, x => x.Count);
        var names = await _db.Pois.AsNoTracking()
            .Where(p => _db.Pois.Any(c => c.ParentPoiId == p.Id))
            .Select(p => new { p.Id, p.Name })
            .ToDictionaryAsync(x => x.Id, x => x.Name);
        return new PoiHierarchy(childCounts, names);
    }

    private sealed record PoiHierarchy(IReadOnlyDictionary<int, int> ChildCounts, IReadOnlyDictionary<int, string> Names);

    // Công dụng: kiểm tra quy tắc khu → quán (một cấp). Trả về (khu cha, thông báo lỗi tiếng Việt).
    private async Task<(Poi? Parent, string? Error)> ResolveParentAsync(int? requestedParentId, Poi? self)
    {
        if (requestedParentId is not int parentId)
            return (null, null);

        if (self != null && parentId == self.Id)
            return (null, "Một địa điểm không thể là khu của chính nó.");

        var parent = await _db.Pois.FirstOrDefaultAsync(p => p.Id == parentId);
        if (parent == null || !parent.IsActive)
            return (null, "Khu ẩm thực được chọn không tồn tại hoặc đã bị ẩn.");

        if (parent.ParentPoiId != null)
            return (null, "Khu được chọn đang là quán của khu khác. Chỉ hỗ trợ một cấp: khu → quán.");

        if (self != null && self.Id != 0 && await _db.Pois.AnyAsync(p => p.ParentPoiId == self.Id && p.IsActive))
            return (null, "Địa điểm này đang có quán, không thể gán vào khu khác. Hãy chuyển hoặc xóa quán trước.");

        return (parent, null);
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    [HttpGet("review")]
    [Authorize(Roles = DashboardAuthentication.Admin)]
    public async Task<IActionResult> GetReviewList(string? province, string? status, CancellationToken cancellationToken)
    {
        var query = _db.Pois.AsNoTracking().Where(p => !p.IsVerified);
        if (!string.IsNullOrWhiteSpace(province))
            query = query.Where(p => p.Province == province.Trim());

        switch (status?.Trim().ToLowerInvariant())
        {
            case null or "" or "all":
                break;
            case "pending":
                query = query.Where(p => p.IsActive);
                break;
            case "rejected":
                query = query.Where(p => !p.IsActive);
                break;
            default:
                return BadRequest(new { message = "Trạng thái duyệt không hợp lệ." });
        }

        return Ok(await query.OrderBy(p => p.Province).ThenBy(p => p.Name).ThenBy(p => p.Id)
            .ToListAsync(cancellationToken));
    }

    [HttpPost("{id}/verify")]
    [Authorize(Roles = DashboardAuthentication.Admin)]
    public async Task<IActionResult> Verify(int id,
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] PoiVerifyDto? corrections, CancellationToken cancellationToken)
    {
        var verifiedAt = DateTime.UtcNow;
        var verifiedBy = User.Identity!.Name;
        var latitude = corrections?.Latitude;
        var longitude = corrections?.Longitude;
        var radius = corrections?.RadiusMeters;
        var updated = await _db.Pois.Where(p => p.Id == id && !p.IsVerified)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(p => p.IsVerified, true)
                .SetProperty(p => p.VerifiedAt, verifiedAt)
                .SetProperty(p => p.VerifiedBy, verifiedBy)
                .SetProperty(p => p.Latitude, p => latitude ?? p.Latitude)
                .SetProperty(p => p.Longitude, p => longitude ?? p.Longitude)
                .SetProperty(p => p.RadiusMeters, p => radius ?? p.RadiusMeters),
                cancellationToken);
        return updated == 0 ? NotFound() : NoContent();
    }

    [HttpPost("{id}/reject")]
    [Authorize(Roles = DashboardAuthentication.Admin)]
    public async Task<IActionResult> Reject(int id, CancellationToken cancellationToken)
    {
        var updated = await _db.Pois.Where(p => p.Id == id && !p.IsVerified)
            .ExecuteUpdateAsync(setters => setters.SetProperty(p => p.IsActive, false), cancellationToken);
        return updated == 0 ? NotFound() : NoContent();
    }

    [HttpPost]
    [Authorize(Roles = DashboardAuthentication.Admin)]
    public async Task<IActionResult> Create([FromBody] PoiCreateDto dto)
    {
        var (parent, error) = await ResolveParentAsync(dto.ParentPoiId > 0 ? dto.ParentPoiId : null, null);
        if (error != null) return BadRequest(new { message = error });

        var poi = new Poi
        {
            Name = dto.Name,
            Description = dto.Description,
            Latitude = dto.Latitude,
            Longitude = dto.Longitude,
            RadiusMeters = dto.RadiusMeters,
            ParentPoiId = parent?.Id,
            // Quán luôn lấy tỉnh của khu cha.
            Province = parent != null ? parent.Province : Clean(dto.Province),
            Category = Clean(dto.Category),
            Address = Clean(dto.Address),
            OpeningHours = Clean(dto.OpeningHours),
            IsActive = true,
            IsVerified = true,
            CreatedAt = DateTime.UtcNow
        };
        _db.Pois.Add(poi);
        await _db.SaveChangesAsync();
        return Ok(poi);
    }

    // Công dụng: upload ảnh POI có giới hạn dung lượng để mobile không tải ảnh quá lớn.
    [HttpPost("{id}/upload-image")]
    [Authorize(Roles = DashboardAuthentication.PoiEditors)]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MaxPoiImageBytes + 16 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxPoiImageBytes)]
    public async Task<IActionResult> UploadImage([FromRoute] int id, IFormFile file, CancellationToken cancellationToken)
    {
        if (!await _access.CanManageAsync(User, id, HttpContext.RequestAborted)) return Forbid();

        var poi = await _db.Pois.FindAsync(id);
        if (poi == null) return NotFound();

        if (file == null || file.Length == 0)
        {
            return BadRequest(new { message = "File ảnh không hợp lệ." });
        }

        if (file.Length > MaxPoiImageBytes)
        {
            return BadRequest(new { message = "Ảnh POI tối đa 2MB để tránh app mobile tải ảnh quá lớn." });
        }

        await using var source = file.OpenReadStream();
        var header = new byte[12];
        var headerLength = await source.ReadAtLeastAsync(header, header.Length, false, cancellationToken);
        var extension = GetPoiImageExtension(header.AsSpan(0, headerLength), file.ContentType);
        if (extension is null)
        {
            return BadRequest(new { message = "Chỉ hỗ trợ ảnh JPEG, PNG hoặc WebP." });
        }

        var folder = Path.Combine(_env.WebRootPath, "images", "pois");
        Directory.CreateDirectory(folder);

        var fileName = $"poi_{id}{extension}";
        var filePath = Path.Combine(folder, fileName);
        var oldImagePath = poi.ImagePath;

        // Publish only a completed image. A cancelled upload keeps the previous image available.
        var temporaryPath = Path.Combine(folder, $".{Guid.NewGuid():N}.tmp");
        try
        {
            await using (var destination = System.IO.File.Create(temporaryPath))
            {
                await destination.WriteAsync(header.AsMemory(0, headerLength), cancellationToken);
                await source.CopyToAsync(destination, cancellationToken);
            }

            cancellationToken.ThrowIfCancellationRequested();
            System.IO.File.Move(temporaryPath, filePath, overwrite: true);
        }
        finally
        {
            System.IO.File.Delete(temporaryPath);
        }

        poi.ImagePath = $"/images/pois/{fileName}";
        await _db.SaveChangesAsync();

        DeleteOldPoiImageIfReplaced(oldImagePath, poi.ImagePath);

        var baseUrl = $"{Request.Scheme}://{Request.Host}";
        return Ok(new { imageUrl = $"{baseUrl}{poi.ImagePath}" });
    }

    private static string? GetPoiImageExtension(ReadOnlySpan<byte> header, string contentType)
    {
        return contentType.ToLowerInvariant() switch
        {
            "image/jpeg" or "image/jpg" when header.StartsWith(new byte[] { 0xff, 0xd8, 0xff }) => ".jpg",
            "image/png" when header.StartsWith(new byte[] { 0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a }) => ".png",
            "image/webp" when header.Length >= 12 && header.StartsWith("RIFF"u8) && header[8..].SequenceEqual("WEBP"u8) => ".webp",
            _ => null
        };
    }

    internal static bool IsServableImageExtension(string? extension) =>
        extension?.ToLowerInvariant() is ".jpg" or ".jpeg" or ".png" or ".webp";

    [HttpPut("{id}")]
    [Authorize(Roles = DashboardAuthentication.PoiEditors)]
    public async Task<IActionResult> Update(int id, [FromBody] PoiUpdateDto dto)
    {
        if (!await _access.CanManageAsync(User, id, HttpContext.RequestAborted)) return Forbid();

        // 1. Tìm POI trong Database
        var poi = await _db.Pois.FindAsync(id);
        if (poi == null) return NotFound("Không tìm thấy địa điểm");

        // 2. Cập nhật các thông tin
        poi.Name = dto.Name;
        poi.Description = dto.Description;
        poi.Latitude = dto.Latitude;
        poi.Longitude = dto.Longitude;
        poi.RadiusMeters = dto.RadiusMeters;

        // Chỉ Admin được đổi khu cha, tỉnh, loại, địa chỉ, giờ mở cửa; Staff gửi lên cũng giữ nguyên giá trị đã lưu.
        // Trường để trống (null) nghĩa là giữ nguyên; ParentPoiId = 0 nghĩa là gỡ quán khỏi khu.
        if (User.IsInRole(DashboardAuthentication.Admin))
        {
            if (dto.ParentPoiId is int requested)
            {
                if (requested <= 0)
                {
                    poi.ParentPoiId = null;
                }
                else
                {
                    var (parent, error) = await ResolveParentAsync(requested, poi);
                    if (error != null) return BadRequest(new { message = error });
                    poi.ParentPoiId = parent!.Id;
                    poi.Province = parent.Province;
                }
            }

            if (dto.Province != null && poi.ParentPoiId == null) poi.Province = Clean(dto.Province);
            if (dto.Category != null) poi.Category = Clean(dto.Category);
            if (dto.Address != null) poi.Address = Clean(dto.Address);
            if (dto.OpeningHours != null) poi.OpeningHours = Clean(dto.OpeningHours);

            if (poi.ParentPoiId != null)
            {
                // Giữ tỉnh của quán khớp với khu cha, kể cả khi khu vừa đổi tỉnh.
                var parentProvince = await _db.Pois.Where(p => p.Id == poi.ParentPoiId)
                    .Select(p => p.Province).SingleOrDefaultAsync();
                poi.Province = parentProvince;
            }
            else
            {
                // Khu đổi tỉnh thì các quán bên trong đổi theo.
                var children = await _db.Pois.Where(p => p.ParentPoiId == poi.Id).ToListAsync();
                foreach (var child in children) child.Province = poi.Province;
            }
        }

        // 3. Lưu thay đổi
        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            if (!PoiExists(id)) return NotFound();
            else throw;
        }

        return Ok(poi);
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = DashboardAuthentication.Admin)]
    public async Task<IActionResult> Delete(int id)
    {
        // 1. Tìm POI kèm theo các bản dịch của nó
        var poi = await _db.Pois
            .Include(p => p.Translations) // Quan trọng: Load luôn các bản dịch để xóa cùng lúc
            .FirstOrDefaultAsync(p => p.Id == id);

        if (poi == null) return NotFound("Không tìm thấy địa điểm để xóa");

        var children = await _db.Pois.Where(p => p.ParentPoiId == id).ToListAsync();
        var activeShops = children.Count(c => c.IsActive);
        if (activeShops > 0)
            return BadRequest(new { message = $"Khu còn {activeShops} quán, hãy chuyển hoặc xóa quán trước." });
        // Quán đã bị từ chối/ẩn thì gỡ khỏi khu để khóa ngoại không chặn việc xóa.
        foreach (var child in children) child.ParentPoiId = null;

        // 2. Xóa các bản dịch liên quan trước (nếu có)
        if (poi.Translations != null && poi.Translations.Any())
        {
            _db.Translations.RemoveRange(poi.Translations);
        }

        // 3. Xóa file ảnh trên ổ cứng (để tránh rác server)
        if (!string.IsNullOrEmpty(poi.ImagePath))
        {
            var filePath = Path.Combine(_env.WebRootPath, poi.ImagePath.TrimStart('/'));
            if (System.IO.File.Exists(filePath))
            {
                System.IO.File.Delete(filePath);
            }
        }

        // 4. Xóa POI
        _db.Pois.Remove(poi);

        await _db.SaveChangesAsync();
        return Ok(new { message = "Đã xóa địa điểm và dữ liệu liên quan thành công" });
    }

    // Hàm hỗ trợ kiểm tra tồn tại
    private bool PoiExists(int id) => _db.Pois.Any(e => e.Id == id);

    // Công dụng: xóa ảnh cũ khi admin thay ảnh POI bằng file khác, tránh giữ tài nguyên thừa trên server.
    private void DeleteOldPoiImageIfReplaced(string? oldImagePath, string? newImagePath)
    {
        if (string.IsNullOrWhiteSpace(oldImagePath) ||
            string.Equals(oldImagePath, newImagePath, StringComparison.OrdinalIgnoreCase) ||
            oldImagePath.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
            oldImagePath.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var oldFilePath = Path.Combine(_env.WebRootPath, oldImagePath.TrimStart('/'));
        if (System.IO.File.Exists(oldFilePath))
        {
            System.IO.File.Delete(oldFilePath);
        }
    }

    // Công dụng: gom mapping POI API để giữ contract cũ và bổ sung field cho GPS/geofence.
    private static PoiDto ToPoiDto(Poi poi, string baseUrl, PoiHierarchy hierarchy)
        => new()
        {
            Id = poi.Id,
            Name = poi.Name,
            Description = poi.Description,
            Latitude = poi.Latitude,
            Longitude = poi.Longitude,
            RadiusMeters = poi.RadiusMeters,
            NearRadiusMeters = CalculateNearRadiusMeters(poi.RadiusMeters),
            Priority = hierarchy.ChildCounts.GetValueOrDefault(poi.Id) > 0 ? AreaPoiPriority : DefaultPoiPriority,
            ImagePath = poi.ImagePath,
            ImageUrl = BuildImageUrl(poi.ImagePath, baseUrl),
            Province = poi.Province,
            Category = poi.Category,
            Address = poi.Address,
            OpeningHours = poi.OpeningHours,
            IsVerified = poi.IsVerified,
            ParentPoiId = poi.ParentPoiId,
            ParentName = poi.ParentPoiId is int parentId ? hierarchy.Names.GetValueOrDefault(parentId) : null,
            ChildCount = hierarchy.ChildCounts.GetValueOrDefault(poi.Id),
            TranslationCount = poi.Translations.Select(t => t.Language).Distinct().Count(),
            Translations = poi.Translations.Select(t => new PoiTranslationDto
            {
                Language = t.Language,
                Text = t.Text
            }).ToList()
        };

    // Công dụng: tạo URL ảnh đầy đủ nhưng vẫn giữ nguyên URL ngoài nếu admin đã lưu sẵn.
    private static string? BuildImageUrl(string? imagePath, string baseUrl)
    {
        if (string.IsNullOrWhiteSpace(imagePath))
        {
            return null;
        }

        var trimmedPath = imagePath.Trim();
        if (trimmedPath.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
            trimmedPath.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            return trimmedPath;
        }

        return $"{baseUrl.TrimEnd('/')}/{trimmedPath.TrimStart('/')}";
    }

    // Công dụng: chuẩn hóa vùng cảnh báo gần để client mới nhận sẵn nearRadiusMeters.
    private static double CalculateNearRadiusMeters(double radiusMeters)
    {
        var effectiveRadius = radiusMeters > 0 ? radiusMeters : DefaultRadiusMeters;
        return effectiveRadius + NearRadiusPaddingMeters;
    }

    // DTO classes
    public record PoiCreateDto(
        string Name,
        string Description,
        [Range(-90d, 90d, ErrorMessage = LatitudeError)] double Latitude,
        [Range(-180d, 180d, ErrorMessage = LongitudeError)] double Longitude,
        [Range(0d, double.MaxValue, ErrorMessage = RadiusError)] double RadiusMeters,
        int? ParentPoiId = null,
        string? Province = null,
        string? Category = null,
        string? Address = null,
        string? OpeningHours = null
    );

    public record PoiVerifyDto(
        [Range(-90d, 90d, ErrorMessage = LatitudeError)] double? Latitude,
        [Range(-180d, 180d, ErrorMessage = LongitudeError)] double? Longitude,
        [Range(0d, double.MaxValue, ErrorMessage = RadiusError)] double? RadiusMeters
    );

    public class PoiDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public string Description { get; set; } = "";
        public double Latitude { get; set; }
        public double Longitude { get; set; }
        public double RadiusMeters { get; set; } = 30;
        public double NearRadiusMeters { get; set; } = DefaultRadiusMeters + NearRadiusPaddingMeters;
        public int Priority { get; set; } = DefaultPoiPriority;

        public string? ImagePath { get; set; }
        public string? ImageUrl { get; set; }
        public string? Province { get; set; }
        public string? Category { get; set; }
        public string? Address { get; set; }
        public string? OpeningHours { get; set; }
        public bool? IsVerified { get; set; }
        public int? ParentPoiId { get; set; }
        public string? ParentName { get; set; }
        public int? ChildCount { get; set; }
        public int? TranslationCount { get; set; }
        public List<PoiTranslationDto>? Translations { get; set; }
    }

    public class PoiTranslationDto
    {
        public string Language { get; set; } = "";
        public string Text { get; set; } = "";
    }

    public record PoiUpdateDto(
        int Id,
        string Name,
        string Description,
        [Range(-90d, 90d, ErrorMessage = LatitudeError)] double Latitude,
        [Range(-180d, 180d, ErrorMessage = LongitudeError)] double Longitude,
        [Range(0d, double.MaxValue, ErrorMessage = RadiusError)] double RadiusMeters,
        int? ParentPoiId = null,
        string? Province = null,
        string? Category = null,
        string? Address = null,
        string? OpeningHours = null
    );
}
