using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebAPI.Authentication;
using Microsoft.EntityFrameworkCore;
using WebAPI.Data;
using WebAPI.Models;
using WebAPI.Models.Entities;

namespace WebAPI.Controllers;

[ApiController]
[Authorize(Roles = DashboardAuthentication.Admin)]
[Route("api/[controller]")]
public class TourController : ControllerBase
{
    private readonly AppDbContext _db;

    public TourController(AppDbContext db)
    {
        _db = db;
    }

    private static IQueryable<TourResponseDto> ProjectTours(IQueryable<Tour> tours) => tours.Select(t => new TourResponseDto(
        t.Id,
        t.Name,
        t.Description,
        t.IsActive,
        t.TourPois
            .OrderBy(tp => tp.Order)
            .Select(tp => new TourStopResponseDto(tp.Order, tp.PoiId, tp.Poi!.Name))
            .ToList()));

    // Công dụng: lấy danh sách tour đang hoạt động kèm thứ tự POI để WebAdmin hiển thị.
    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> GetAll()
    {
        var tours = await ProjectTours(_db.Tours.Where(t => t.IsActive))
            .ToListAsync();

        return Ok(tours);
    }

    // Công dụng: tạo tour mới và lưu danh sách POI theo thứ tự người quản trị chọn.
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] TourDto dto)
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
        return Ok(await ProjectTours(_db.Tours.Where(t => t.Id == tour.Id)).SingleAsync());
    }

    // Công dụng: cập nhật thông tin tour và thay lại lộ trình POI theo thứ tự mới.
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, [FromBody] TourDto dto)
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

        tour.Name = dto.Name.Trim();
        tour.Description = dto.Description?.Trim() ?? "";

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
        return Ok(await ProjectTours(_db.Tours.Where(t => t.Id == tour.Id)).SingleAsync());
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
}

public record TourDto(string Name, string Description, List<int> PoiIds);
