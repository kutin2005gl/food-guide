using System.Globalization;
using System.Security.Claims;
using System.Security.Cryptography;
using BCrypt.Net;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebAPI.Authentication;
using WebAPI.Data;
using WebAPI.Models.Entities;

namespace WebAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = DashboardAuthentication.Admin)]
public class AuthController(AppDbContext db, JwtTokens tokens) : ControllerBase
{
    private static readonly string MissingAccountHash =
        BCrypt.Net.BCrypt.HashPassword(Convert.ToHexString(RandomNumberGenerator.GetBytes(32)));

    [HttpPost("login")]
    [AllowAnonymous]
    [RequestLimits.Policy(RequestLimits.Login)]
    [RequestSizeLimit(4 * 1024)]
    public async Task<IActionResult> Login([FromBody] LoginDto dto)
    {
        var user = await db.AdminUsers.AsNoTracking()
            .FirstOrDefaultAsync(u => u.Username == dto.Username);

        if (!PasswordMatches(dto.Password, user?.PasswordHash ?? MissingAccountHash) || user is null)
            return Unauthorized(new { message = "Tên đăng nhập hoặc mật khẩu không đúng." });

        if (!user.IsActive)
            return Unauthorized(new { message = "Tài khoản đã bị khóa. Liên hệ Admin để mở khóa." });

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

        if (dto.Role == DashboardAuthentication.Staff && dto.PoiId is int poiId &&
            !await db.Pois.AnyAsync(p => p.Id == poiId))
            return BadRequest(new { message = "Không tìm thấy địa điểm được gán." });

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

    [HttpPut("users/{id}/toggle")]
    public async Task<IActionResult> ToggleActive(int id)
    {
        if (User.FindFirstValue(ClaimTypes.NameIdentifier) == id.ToString(CultureInfo.InvariantCulture))
            return BadRequest(new { message = "Bạn không thể khóa tài khoản của chính mình." });

        var user = await db.AdminUsers.FindAsync(id);
        if (user == null) return NotFound();

        user.IsActive = !user.IsActive;
        await db.SaveChangesAsync();

        return Ok(new { user.IsActive });
    }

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
}
