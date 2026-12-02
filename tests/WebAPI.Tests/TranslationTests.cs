using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace WebAPI.Tests;

public sealed class TranslationTests
{
    [Fact]
    public async Task AdminCanSaveAndDeleteTheSourceTranslation()
    {
        const string route = "/api/translation";
        await using var factory = new ApiFactory();
        using var guest = factory.CreateClient();
        using var admin = factory.CreateClient();
        await factory.AuthenticateAsAdminAsync(admin);
        using var database = factory.OpenDatabaseContext();
        // With one supported language, saving the source requires no external translation service.
        await database.SupportedLanguages.Where(language => language.Code != "vi").ExecuteDeleteAsync();

        var body = new { poiId = 1, language = "vi", text = "Updated narration" };
        using var save = await admin.PostAsJsonAsync(route, body);
        Assert.Equal(HttpStatusCode.OK, save.StatusCode);
        var translations = await guest.GetFromJsonAsync<JsonElement[]>($"{route}/{body.poiId}");
        var saved = Assert.Single(translations!, item => item.GetProperty("language").GetString() == body.language);
        Assert.Equal(body.text, saved.GetProperty("text").GetString());
        Assert.Equal(body.poiId, saved.GetProperty("poiId").GetInt32());

        var stats = await admin.GetFromJsonAsync<JsonElement>($"{route}/stats");
        var vietnamese = Assert.Single(stats.GetProperty("byLanguage").EnumerateArray(),
            item => item.GetProperty("language").GetString() == body.language);
        Assert.Equal(await database.Pois.CountAsync(), vietnamese.GetProperty("totalRequired").GetInt32());

        var id = saved.GetProperty("id").GetInt32();
        using var delete = await admin.DeleteAsync($"{route}/{id}");
        Assert.Equal(HttpStatusCode.OK, delete.StatusCode);
        var remaining = await guest.GetFromJsonAsync<JsonElement[]>($"{route}/{body.poiId}");
        Assert.DoesNotContain(remaining!, item => item.GetProperty("id").GetInt32() == id);

        using var missing = await admin.DeleteAsync($"{route}/{id}");
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }
}
