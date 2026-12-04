using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WebAPI.Data;
using Xunit;

namespace WebAPI.Tests;

public sealed class ApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task StartupAppliesAllMigrations()
    {
        using var scope = factory.Services.CreateScope();
        var database = scope.ServiceProvider.GetRequiredService<AppDbContext>().Database;

        var appliedMigrations = (await database.GetAppliedMigrationsAsync()).ToArray();

        Assert.NotEmpty(appliedMigrations);
        Assert.Equal(database.GetMigrations(), appliedMigrations);
    }

    [Fact]
    public async Task GetLanguagesReturnsSeededLanguages()
    {
        using var client = factory.CreateClient();

        var languages = await client.GetFromJsonAsync<SupportedLanguage[]>("/api/language");

        Assert.NotNull(languages);
        Assert.Equal(new[] { "en", "fr", "ja", "ko", "vi", "zh" }, languages.Select(language => language.Code).Order());
    }

    [Fact]
    public async Task GetPoisReturnsOk()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/api/poi");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
