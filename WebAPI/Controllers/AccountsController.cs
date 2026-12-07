using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebAPI.Authentication;
using WebAPI.Data;
using WebAPI.Models.Entities;

namespace WebAPI.Controllers;

/// <summary>Quản lý tài khoản theo khu ẩm thực: Staff phụ trách cả khu hoặc một quán (chỉ Admin).</summary>
[ApiController]
[Route("api/accounts")]
[Authorize(Roles = DashboardAuthentication.Admin)]
public class AccountsController(AppDbContext db) : ControllerBase
{
    private const string ScopeArea = "area";
    private const string ScopeShop = "shop";
    private const string ScopeRequired = "Staff phải được giao một khu hoặc một quán đang hoạt động.";

    // Công dụng: danh sách khu kèm Staff phụ trách (cả khu hoặc một quán) và các quán trong khu.
    [HttpGet("areas")]
    public async Task<IActionResult> GetAreas(CancellationToken cancellationToken)
    {
        var pois = await db.Pois.AsNoTracking()
            .Where(p => p.IsActive)
            .Select(p => new { p.Id, p.Name, p.Province, p.ParentPoiId, p.Category })
            .ToListAsync(cancellationToken);
        var shopsByArea = pois.Where(p => p.ParentPoiId != null).ToLookup(p => p.ParentPoiId!.Value);
        var staff = await LoadStaffAsync(cancellationToken);
        var lookup = pois.Select(p => (p.Id, p.Name, p.ParentPoiId)).ToList();

        var areas = pois
            .Where(p => p.ParentPoiId == null && (p.Category != null || shopsByArea.Contains(p.Id)))
            .OrderBy(p => p.Name)
            .Select(area =>
            {
                var shops = shopsByArea[area.Id].OrderBy(s => s.Name).ToList();
                var shopIds = shops.Select(s => s.Id).ToHashSet();
                var people = staff
                    .Where(s => s.PoiId == area.Id || (s.PoiId is int id && shopIds.Contains(id)))
                    .Select(s => ToPerson(s, lookup))
                    .OrderBy(s => s.Scope == ScopeArea ? 0 : 1).ThenBy(s => s.Username)
                    .ToList();
                return new
                {
                    area.Id,
                    area.Name,
                    area.Province,
                    Shops = shops.Select(s => new { s.Id, s.Name }).ToList(),
                    Staff = people
                };
            })
            .ToList();
        return Ok(areas);
    }

    // Công dụng: danh sách mọi tài khoản kèm phạm vi phụ trách.
    [HttpGet("people")]
    public async Task<IActionResult> GetPeople(CancellationToken cancellationToken)
    {
        var users = await db.AdminUsers.AsNoTracking().OrderBy(u => u.Username).ToListAsync(cancellationToken);
        var pois = await db.Pois.AsNoTracking()
            .Select(p => new { p.Id, p.Name, p.ParentPoiId })
            .ToListAsync(cancellationToken);
        var lookup = pois.Select(p => (p.Id, p.Name, p.ParentPoiId)).ToList();
        return Ok(users.Select(u => ToPerson(u, lookup)).ToList());
    }

    // Công dụng: giao một Staff có sẵn phụ trách một khu (cả khu) hoặc một quán.
    [HttpPut("{id:int}/assignment")]
    public async Task<IActionResult> Assign(int id, [FromBody] AssignmentDto dto, CancellationToken cancellationToken)
    {
        var user = await db.AdminUsers.FindAsync([id], cancellationToken);
        if (user is null) return NotFound(new { message = "Không tìm thấy tài khoản." });
        if (user.Role != DashboardAuthentication.Staff)
            return BadRequest(new { message = "Chỉ có thể giao phụ trách cho tài khoản Staff." });
        if (!await IsActivePoiAsync(dto.PoiId, cancellationToken))
            return BadRequest(new { message = ScopeRequired });

        user.PoiId = dto.PoiId;
        await db.SaveChangesAsync(cancellationToken);
        return Ok(await ToPersonAsync(user, cancellationToken));
    }

    // Công dụng: gỡ phân công của Staff (PoiId = null).
    [HttpDelete("{id:int}/assignment")]
    public async Task<IActionResult> Unassign(int id, CancellationToken cancellationToken)
    {
        var user = await db.AdminUsers.FindAsync([id], cancellationToken);
        if (user is null) return NotFound(new { message = "Không tìm thấy tài khoản." });
        if (user.Role != DashboardAuthentication.Staff)
            return BadRequest(new { message = "Chỉ có thể gỡ phân công của tài khoản Staff." });

        user.PoiId = null;
        await db.SaveChangesAsync(cancellationToken);
        return Ok(await ToPersonAsync(user, cancellationToken));
    }

    // Công dụng: tạo Staff mới đã gắn sẵn phạm vi.
    [HttpPost("staff")]
    public async Task<IActionResult> CreateStaff([FromBody] CreateStaffDto dto, CancellationToken cancellationToken)
    {
        var username = dto.Username?.Trim() ?? "";
        if (username.Length == 0)
            return BadRequest(new { message = "Vui lòng nhập tên đăng nhập." });
        if ((dto.Password ?? "").Length < 8)
            return BadRequest(new { message = "Mật khẩu phải có ít nhất 8 ký tự." });
        if (!await IsActivePoiAsync(dto.PoiId, cancellationToken))
            return BadRequest(new { message = ScopeRequired });
        if (await db.AdminUsers.AnyAsync(u => u.Username == username, cancellationToken))
            return BadRequest(new { message = "Tài khoản đã tồn tại" });

        var user = new AdminUser
        {
            Username = username,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password),
            FullName = dto.FullName?.Trim() ?? "",
            Role = DashboardAuthentication.Staff,
            PoiId = dto.PoiId,
            CreatedAt = DateTime.UtcNow
        };
        db.AdminUsers.Add(user);
        await db.SaveChangesAsync(cancellationToken);
        return Ok(await ToPersonAsync(user, cancellationToken));
    }

    // Công dụng: bật hoặc khóa tài khoản; không tự khóa mình, không khóa Admin cuối cùng.
    [HttpPut("{id:int}/active")]
    public async Task<IActionResult> SetActive(int id, [FromBody] ActiveDto dto, CancellationToken cancellationToken)
    {
        var user = await db.AdminUsers.FindAsync([id], cancellationToken);
        if (user is null) return NotFound(new { message = "Không tìm thấy tài khoản." });

        if (!dto.IsActive)
        {
            if (User.FindFirstValue(ClaimTypes.NameIdentifier) == id.ToString(CultureInfo.InvariantCulture))
                return BadRequest(new { message = "Bạn không thể khóa tài khoản của chính mình." });

            if (user.Role == DashboardAuthentication.Admin && user.IsActive &&
                !await db.AdminUsers.AnyAsync(u => u.Id != id && u.Role == DashboardAuthentication.Admin && u.IsActive, cancellationToken))
                return BadRequest(new { message = "Không thể khóa Admin đang hoạt động cuối cùng." });
        }
        else if (user.Role == DashboardAuthentication.Staff && !await IsActivePoiAsync(user.PoiId, cancellationToken))
        {
            return BadRequest(new { message = ScopeRequired });
        }

        user.IsActive = dto.IsActive;
        await db.SaveChangesAsync(cancellationToken);
        return Ok(await ToPersonAsync(user, cancellationToken));
    }

    private Task<bool> IsActivePoiAsync(int? poiId, CancellationToken cancellationToken) =>
        poiId is int id
            ? db.Pois.AnyAsync(p => p.Id == id && p.IsActive, cancellationToken)
            : Task.FromResult(false);

    private Task<List<AdminUser>> LoadStaffAsync(CancellationToken cancellationToken) =>
        db.AdminUsers.AsNoTracking()
            .Where(u => u.Role == DashboardAuthentication.Staff && u.PoiId != null)
            .ToListAsync(cancellationToken);

    private async Task<Person> ToPersonAsync(AdminUser user, CancellationToken cancellationToken)
    {
        var pois = await db.Pois.AsNoTracking()
            .Select(p => new { p.Id, p.Name, p.ParentPoiId })
            .ToListAsync(cancellationToken);
        return ToPerson(user, pois.Select(p => (p.Id, p.Name, p.ParentPoiId)).ToList());
    }

    // Phạm vi: "area" khi PoiId là một khu (không có khu cha), "shop" khi là một quán; PasswordHash không bao giờ được trả về.
    private static Person ToPerson(AdminUser user, List<(int Id, string Name, int? ParentPoiId)> pois)
    {
        string? scope = null;
        int? areaId = null, shopId = null;
        string? areaName = null, shopName = null;
        if (user.Role == DashboardAuthentication.Staff && pois.FirstOrDefault(p => p.Id == user.PoiId) is { Id: > 0 } poi)
        {
            if (poi.ParentPoiId is int parentId)
            {
                scope = ScopeShop;
                shopId = poi.Id;
                shopName = poi.Name;
                areaId = parentId;
                areaName = pois.FirstOrDefault(p => p.Id == parentId).Name;
            }
            else
            {
                scope = ScopeArea;
                areaId = poi.Id;
                areaName = poi.Name;
            }
        }

        return new Person(user.Id, user.Username, user.FullName, user.Role, user.IsActive, user.CreatedAt,
            user.PoiId, scope, areaId, areaName, shopId, shopName);
    }

    public record AssignmentDto(int? PoiId);
    public record CreateStaffDto(string? Username, string? Password, string? FullName, int? PoiId);
    public record ActiveDto(bool IsActive);

    public record Person(
        int Id, string Username, string FullName, string Role, bool IsActive, DateTime CreatedAt,
        int? PoiId, string? Scope, int? AreaId, string? AreaName, int? ShopId, string? ShopName);
}
