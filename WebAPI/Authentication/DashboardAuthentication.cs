using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using WebAPI.Data;

namespace WebAPI.Authentication;

internal static class DashboardAuthentication
{
    public const string Admin = "Admin";
    public const string Staff = "Staff";
    public const string PoiEditors = Admin + "," + Staff;
    private const string AssignedPoi = "poi_id";

    public static void AddDashboardAuthentication(this IServiceCollection services)
    {
        services.AddSingleton<JwtTokens>();
        services.AddScoped<IPoiAccess, PoiAccess>();
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<JwtTokens>((options, tokens) =>
            {
                options.MapInboundClaims = false;
                options.IncludeErrorDetails = false;
                options.TokenValidationParameters = tokens.ValidationParameters;
                options.Events = new JwtBearerEvents { OnTokenValidated = LoadCurrentUserAsync };
            });

        services.AddAuthorizationBuilder().SetFallbackPolicy(new AuthorizationPolicyBuilder()
            .RequireAuthenticatedUser()
            .Build());
    }

    // Công dụng: POI mà Staff được giao (khu hoặc quán); null nếu không phải Staff hoặc chưa được gán.
    public static int? AssignedPoiId(this ClaimsPrincipal user) =>
        user.IsInRole(Staff) &&
        int.TryParse(user.FindFirstValue(AssignedPoi), NumberStyles.None, CultureInfo.InvariantCulture, out var id)
            ? id
            : null;

    public static bool CanViewUnverifiedPois(this ClaimsPrincipal user) =>
        user.IsInRole(Admin) || user.IsInRole(Staff);

    private static async Task LoadCurrentUserAsync(TokenValidatedContext context)
    {
        if (!int.TryParse(context.Principal?.FindFirstValue(JwtRegisteredClaimNames.Sub),
                NumberStyles.None, CultureInfo.InvariantCulture, out var id))
        {
            context.Fail("Invalid account identifier.");
            return;
        }

        var db = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
        var user = await db.AdminUsers.AsNoTracking()
            .Where(u => u.Id == id && u.IsActive)
            .Select(u => new { u.Username, u.Role, u.PoiId })
            .SingleOrDefaultAsync(context.HttpContext.RequestAborted);

        if (user is null)
        {
            context.Fail("Account is unavailable.");
            return;
        }

        var identity = new ClaimsIdentity(context.Scheme.Name);
        identity.AddClaim(new Claim(ClaimTypes.NameIdentifier, id.ToString(CultureInfo.InvariantCulture)));
        identity.AddClaim(new Claim(ClaimTypes.Name, user.Username));
        identity.AddClaim(new Claim(ClaimTypes.Role, user.Role));
        if (user.PoiId is int poiId)
        {
            identity.AddClaim(new Claim(AssignedPoi, poiId.ToString(CultureInfo.InvariantCulture)));
        }

        context.Principal = new ClaimsPrincipal(identity);
    }
}
