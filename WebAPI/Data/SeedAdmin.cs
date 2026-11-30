using Microsoft.EntityFrameworkCore;
using WebAPI.Authentication;
using WebAPI.Models.Entities;

namespace WebAPI.Data;

internal static class SeedAdmin
{
    private const string PlaceholderHash = "$2a$11$rBnqmPnFjQFnXcJZCJRfUOZjHvBNOGKcMmJJKNJaGpGcBFQ9ABCDE";

    public static async Task ApplyAsync(AppDbContext db, IConfiguration configuration, ILogger logger)
    {
        var password = configuration["SeedAdmin:Password"];
        if (string.IsNullOrWhiteSpace(password))
        {
            logger.LogWarning("SeedAdmin:Password is missing. For local Development, run dotnet user-secrets set SeedAdmin:Password <password> --project WebAPI/WebAPI.csproj.");
            return;
        }

        var username = configuration["SeedAdmin:Username"]?.Trim();
        if (string.IsNullOrEmpty(username))
            username = "admin";

        await using var transaction = await db.Database.BeginTransactionAsync();
        var account = await db.AdminUsers.FirstOrDefaultAsync(u => u.Username == username);
        if (account is null)
        {
            db.AdminUsers.Add(new AdminUser
            {
                Username = username,
                FullName = "Quản trị viên",
                Role = DashboardAuthentication.Admin,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(password),
                CreatedAt = DateTime.UtcNow
            });
        }
        else if (account.Role == DashboardAuthentication.Admin && account.PasswordHash == PlaceholderHash)
        {
            account.PasswordHash = BCrypt.Net.BCrypt.HashPassword(password);
        }

        await db.SaveChangesAsync();
        await transaction.CommitAsync();
    }
}
