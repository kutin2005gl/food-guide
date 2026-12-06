using System.Globalization;
using System.Security.Claims;
using System.Security.Cryptography;
using BCrypt.Net;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebAPI.Authentication;
using WebAPI.Data;
using WebAPI.Monitoring;
using WebAPI.Models.Entities;

namespace WebAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = DashboardAuthentication.Admin)]
public class AuthController(AppDbContext db, JwtTokens tokens, LoginSecurityStore security, ILogger<AuthController> logger)
    : ControllerBase
{
    private static readonly string MissingAccountHash =
        BCrypt.Net.BCrypt.HashPassword(Convert.ToHexString(RandomNumberGenerator.GetBytes(32)));
    private const string StaffPoiRequired = "Tài khoản Staff phải được gán một địa điểm đang hoạt động.";

    [HttpPost("login")]
    [AllowAnonymous]
    [RequestLimits.Policy(RequestLimits.Login)]
    [RequestSizeLimit(4 * 1024)]
    public async Task<IActionResult> Login([FromBody] LoginDto dto)
    {
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        if (security.TryGetLock(dto.Username, out var remaining))
        {
            security.RecordLocked(dto.Username, ip);
            Response.Headers.RetryAfter = ((int)Math.Ceiling(remaining.TotalSeconds)).ToString(CultureInfo.InvariantCulture);
            return StatusCode(StatusCodes.Status429TooManyRequests, new
            {
                message = $"Đăng nhập sai quá nhiều lần. Tài khoản bị khóa tạm thời, thử lại sau {Math.Ceiling(remaining.TotalMinutes):0} phút."
            });
        }

        var user = await db.AdminUsers.AsNoTracking()
            .FirstOrDefaultAsync(u => u.Username == dto.Username);

        if (!PasswordMatches(dto.Password, user?.PasswordHash ?? MissingAccountHash) || user is null)
        {
            if (security.RecordFailure(dto.Username, ip))
                logger.LogWarning("Tài khoản \"{Username}\" bị khóa tạm {Minutes} phút sau {Failures} lần đăng nhập sai liên tiếp.",
                    LoginSecurityStore.NormalizeUsername(dto.Username), LoginSecurityStore.LockMinutes, LoginSecurityStore.MaxFailures);
            return Unauthorized(new { message = "Tên đăng nhập hoặc mật khẩu không đúng." });
        }

        if (!user.IsActive)
        {
            security.RecordFailure(dto.Username, ip, countsTowardLock: false);
            return Unauthorized(new { message = "Tài khoản đã bị khóa. Liên hệ Admin để mở khóa." });
        }

        security.RecordSuccess(dto.Username, ip);

        var (token, expiresAt) = tokens.Issue(user.Id);

        return Ok(new
        {
            message = "Đăng nhập thành công",
            user.Username,
            user.FullName,
            user.Role,
            user.PoiId,
            token,
            expiresAt
        });
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterDto dto)
    {
        if (dto.Role is not (DashboardAuthentication.Admin or DashboardAuthentication.Staff))
            return BadRequest(new { message = "Vai trò phải là Admin hoặc Staff." });

        if (dto.Password.Length < 8)
            return BadRequest(new { message = "Mật khẩu phải có ít nhất 8 ký tự." });

        if (dto.Role == DashboardAuthentication.Staff && !await IsActivePoiAsync(dto.PoiId))
            return BadRequest(new { message = StaffPoiRequired });

        var exists = await db.AdminUsers
            .AnyAsync(u => u.Username == dto.Username);

        if (exists)
            return BadRequest(new { message = "Tài khoản đã tồn tại" });

        var hash = BCrypt.Net.BCrypt.HashPassword(dto.Password);
        db.AdminUsers.Add(new AdminUser
        {
            Username = dto.Username,
            PasswordHash = hash,
            FullName = dto.FullName,
            Role = dto.Role,
            PoiId = dto.PoiId,
            CreatedAt = DateTime.UtcNow
        });

        await db.SaveChangesAsync();
        return Ok(new { message = "Tạo tài khoản thành công" });
    }

    [HttpGet("users")]
    public async Task<IActionResult> GetUsers()
    {
        var users = await db.AdminUsers
            .Select(u => new
            {
                u.Id,
                u.Username,
                u.FullName,
                u.Role,
                u.PoiId,
                u.IsActive
            })
            .ToListAsync();
        return Ok(users);
    }

    [HttpPut("users/{id}")]
    public async Task<IActionResult> UpdateUser(int id, [FromBody] UpdateUserDto dto)
    {
        if (dto.Role is not (DashboardAuthentication.Admin or DashboardAuthentication.Staff))
            return BadRequest(new { message = "Vai trò phải là Admin hoặc Staff." });

        var user = await db.AdminUsers.FindAsync(id);
        if (user is null) return NotFound();

        if (User.FindFirstValue(ClaimTypes.NameIdentifier) == id.ToString(CultureInfo.InvariantCulture) &&
            dto.Role != user.Role)
            return BadRequest(new { message = "Bạn không thể đổi vai trò của chính mình." });

        if (dto.Role == DashboardAuthentication.Staff && !await IsActivePoiAsync(dto.PoiId))
            return BadRequest(new { message = StaffPoiRequired });

        user.Role = dto.Role;
        user.PoiId = dto.PoiId;
        await db.SaveChangesAsync();
        return Ok(new { message = "Cập nhật tài khoản thành công." });
    }

    [HttpPut("users/{id}/toggle")]
    public async Task<IActionResult> ToggleActive(int id)
    {
        if (User.FindFirstValue(ClaimTypes.NameIdentifier) == id.ToString(CultureInfo.InvariantCulture))
            return BadRequest(new { message = "Bạn không thể khóa tài khoản của chính mình." });

        var user = await db.AdminUsers.FindAsync(id);
        if (user == null) return NotFound();

        if (!user.IsActive && user.Role == DashboardAuthentication.Staff && !await IsActivePoiAsync(user.PoiId))
            return BadRequest(new { message = StaffPoiRequired });

        user.IsActive = !user.IsActive;
        await db.SaveChangesAsync();

        return Ok(new { user.IsActive });
    }

    private async Task<bool> IsActivePoiAsync(int? poiId) =>
        poiId is int id && await db.Pois.AnyAsync(p => p.Id == id && p.IsActive);

    private static bool PasswordMatches(string password, string hash)
    {
        try
        {
            return BCrypt.Net.BCrypt.Verify(password, hash);
        }
        catch (Exception ex) when (ex is SaltParseException or ArgumentException or FormatException or IndexOutOfRangeException)
        {
            return false;
        }
    }

    public record LoginDto(string Username, string Password);
    public record RegisterDto(string Username, string Password, string FullName, string Role, int? PoiId);
    public record UpdateUserDto(string Role, int? PoiId);
}
