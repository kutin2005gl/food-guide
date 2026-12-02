using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace WebAPI.Tests;

public sealed class UserManagementTests
{
    [Fact]
    public async Task UserListReflectsBothToggleTransitions()
    {
        const string usersRoute = "/api/auth/users";
        const string username = "test-staff";
        await using var factory = new ApiFactory();
        using var admin = factory.CreateClient();
        await factory.AuthenticateAsAdminAsync(admin);

        using var register = await admin.PostAsJsonAsync("/api/auth/register",
            new { username, password = "Test-staff-password-1", fullName = "Test staff", role = "Staff", poiId = 1 });
        Assert.Equal(HttpStatusCode.OK, register.StatusCode);
        var user = await ReadStaffAsync();
        Assert.Equal("Test staff", user.GetProperty("fullName").GetString());
        Assert.Equal("Staff", user.GetProperty("role").GetString());
        Assert.Equal(1, user.GetProperty("poiId").GetInt32());
        Assert.True(user.GetProperty("isActive").GetBoolean());
        Assert.False(user.TryGetProperty("passwordHash", out _));
        var id = user.GetProperty("id").GetInt32();

        foreach (var expected in new[] { false, true })
        {
            using var toggle = await admin.PutAsync($"{usersRoute}/{id}/toggle", null);
            Assert.Equal(HttpStatusCode.OK, toggle.StatusCode);
            var response = await toggle.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal(expected, response.GetProperty("isActive").GetBoolean());
            Assert.Equal(expected, (await ReadStaffAsync()).GetProperty("isActive").GetBoolean());
        }

        using var missing = await admin.PutAsync($"{usersRoute}/{int.MaxValue}/toggle", null);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        using var invalid = await admin.PutAsync($"{usersRoute}/invalid/toggle", null);
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);

        async Task<JsonElement> ReadStaffAsync()
        {
            var users = await admin.GetFromJsonAsync<JsonElement[]>(usersRoute);
            return Assert.Single(users!, item => item.GetProperty("username").GetString() == username);
        }
    }
}
