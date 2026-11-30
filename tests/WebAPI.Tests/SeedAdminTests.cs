using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Configuration;
using WebAPI.Models.Entities;
using Xunit;

namespace WebAPI.Tests;

public sealed class SeedAdminTests
{
    private const string PreviousMigration = "20260425023000_AddAppUsageEvents";
    private const string Password = "test-startup-password";

    [Fact]
    public async Task StartupReplacesLegacyPlaceholderAndEnablesLogin()
    {
        await using var factory = WithSeedPassword();
        await using var db = factory.OpenDatabaseContext();
        await db.GetService<IMigrator>().MigrateAsync(PreviousMigration);
        var previous = await db.AdminUsers.AsNoTracking().SingleAsync(u => u.Username == "admin");

        using var client = factory.CreateClient();
        var updated = await db.AdminUsers.AsNoTracking().SingleAsync(u => u.Username == "admin");
        Assert.Equal(previous.Id, updated.Id);
        Assert.NotEqual(previous.PasswordHash, updated.PasswordHash);
        Assert.True(BCrypt.Net.BCrypt.Verify(Password, updated.PasswordHash));
        using var response = await client.PostAsJsonAsync("/api/Auth/login", new { username = "admin", password = Password });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task StartupCreatesConfiguredAdminWhenMissing()
    {
        const string username = "test-configured-admin";
        await using var factory = WithSeedPassword(username);
        using var client = factory.CreateClient();
        await using var db = factory.OpenDatabaseContext();
        var admin = await db.AdminUsers.SingleAsync(u => u.Username == username);

        Assert.Equal("Admin", admin.Role);
        Assert.True(admin.IsActive);
        Assert.True(BCrypt.Net.BCrypt.Verify(Password, admin.PasswordHash));
        using var response = await client.PostAsJsonAsync("/api/Auth/login", new { username, password = Password });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task StartupMigrationAndSeederPreserveExistingAdminWithRealPassword()
    {
        await using var factory = WithSeedPassword();
        await using var db = factory.OpenDatabaseContext();
        await db.GetService<IMigrator>().MigrateAsync(PreviousMigration);
        var admin = await db.AdminUsers.SingleAsync(u => u.Username == "admin");
        admin.PasswordHash = BCrypt.Net.BCrypt.HashPassword("existing-test-password", 4);
        admin.FullName = "Quản trị viên hiện có";
        admin.PoiId = 2;
        admin.IsActive = false;
        await db.SaveChangesAsync();
        var before = AccountValues(admin);

        using var client = factory.CreateClient();

        Assert.Equal(db.Database.GetMigrations(), await db.Database.GetAppliedMigrationsAsync());
        var actual = await db.AdminUsers.AsNoTracking().SingleAsync();
        Assert.Equal(before, AccountValues(actual));
    }

    [Fact]
    public async Task StartupWithoutPasswordLeavesLegacyPlaceholderAlone()
    {
        await using var factory = new ApiFactory();
        await using var db = factory.OpenDatabaseContext();
        await db.GetService<IMigrator>().MigrateAsync(PreviousMigration);
        var before = await db.AdminUsers.AsNoTracking().SingleAsync();

        using var client = factory.CreateClient();

        var actual = await db.AdminUsers.AsNoTracking().SingleAsync();
        Assert.Equal(AccountValues(before), AccountValues(actual));
    }

    private static ApiFactory WithSeedPassword(string? username = null) => new(configuration => configuration.AddInMemoryCollection(
        new Dictionary<string, string?> { ["SeedAdmin:Username"] = username, ["SeedAdmin:Password"] = Password }));

    private static object AccountValues(AdminUser user) => new
    {
        user.Id, user.Username, user.PasswordHash, user.FullName, user.Role, user.PoiId, user.CreatedAt, user.IsActive
    };
}
