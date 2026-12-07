using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace WebAPI.Tests;

public sealed class LanguageTests
{
    [Fact]
    public async Task AdminCanAddAndRemoveAPublicLanguage()
    {
        const string route = "/api/language";
        await using var factory = new ApiFactory();
        using var guest = factory.CreateClient();
        using var admin = factory.CreateClient();
        await factory.AuthenticateAsAdminAsync(admin);

        var language = new SupportedLanguage { Code = "es", Name = "Spanish", VoiceName = "es-ES-ElviraNeural" };
        using var add = await admin.PostAsJsonAsync(route, language);
        Assert.Equal(HttpStatusCode.OK, add.StatusCode);
        var created = await add.Content.ReadFromJsonAsync<SupportedLanguage>();
        Assert.NotNull(created);
        Assert.True(created.Id > 0);

        var languages = await guest.GetFromJsonAsync<SupportedLanguage[]>(route);
        var listed = Assert.Single(languages!, item => item.Id == created.Id);
        Assert.Equal(language.Code, listed.Code);
        Assert.Equal(language.Name, listed.Name);
        Assert.Equal(language.VoiceName, listed.VoiceName);

        using var delete = await admin.DeleteAsync($"{route}/{created.Id}");
        Assert.Equal(HttpStatusCode.OK, delete.StatusCode);
        Assert.DoesNotContain((await guest.GetFromJsonAsync<SupportedLanguage[]>(route))!, item => item.Id == created.Id);

        using var missing = await admin.DeleteAsync($"{route}/{created.Id}");
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        using var invalid = await admin.PostAsJsonAsync(route, new { code = 123 });
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
    }
}
