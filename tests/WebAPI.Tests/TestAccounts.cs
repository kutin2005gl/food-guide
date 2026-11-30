using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using WebAPI.Data;
using WebAPI.Models.Entities;

namespace WebAPI.Tests;

internal static class TestAccounts
{
    // Creates an Admin account in the test database and sends its token with every later request.
    public static async Task AuthenticateAsAdminAsync(this ApiFactory factory, HttpClient client)
    {
        const string username = "test-admin";
        const string password = "Test-admin-password-1";
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.AdminUsers.Add(new AdminUser
            {
                Username = username,
                FullName = "Test admin",
                Role = "Admin",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(password),
                CreatedAt = DateTime.UtcNow
            });
            await db.SaveChangesAsync();
        }

        using var login = await client.PostAsJsonAsync("/api/auth/login", new { username, password });
        login.EnsureSuccessStatusCode();
        var token = (await login.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("token").GetString();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
    }
}
