using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using WebAPI.Data;

namespace WebAPI.Authentication;

/// <summary>Kiểm tra tài khoản dashboard có được quản lý một POI hay không (Admin: tất cả; Staff: khu được giao và các quán trong khu).</summary>
public interface IPoiAccess
{
    Task<bool> CanManageAsync(ClaimsPrincipal user, int poiId, CancellationToken cancellationToken = default);
}

internal sealed class PoiAccess(AppDbContext db) : IPoiAccess
{
    public async Task<bool> CanManageAsync(ClaimsPrincipal user, int poiId, CancellationToken cancellationToken = default)
    {
        if (user.IsInRole(DashboardAuthentication.Admin)) return true;
        if (user.AssignedPoiId() is not int scope) return false;
        if (poiId == scope) return true;

        // Staff giữ khu thì được quản lý cả các quán thuộc khu đó.
        return await db.Pois.AsNoTracking().AnyAsync(p => p.Id == poiId && p.ParentPoiId == scope, cancellationToken);
    }
}
