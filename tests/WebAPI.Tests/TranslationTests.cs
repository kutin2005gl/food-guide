using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using GTranslate.Translators;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using WebAPI.Services;
using Xunit;

namespace WebAPI.Tests;

public sealed class TranslationTests
{
    [Fact]
    public async Task SavingEnglishPreservesVietnameseAndManualFrenchAndFillsMissingJapanese()
    {
        const string vietnameseText = "Bản thuyết minh gốc.";
        const string frenchText = "Texte corrigé à la main.";
        const string englishText = "Edited English narration.";
        var translatedLanguages = new List<string>();
        await using var factory = new ApiFactory();
        await using var host = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.AddSingleton<TranslateService>(new StubTranslator((_, _, language) =>
            {
                translatedLanguages.Add(language);
                return Task.FromResult(($"Automatic translation into {language}", true));
            }))));
        using var admin = host.CreateClient();
        await factory.AuthenticateAsAdminAsync(admin);

        await using var database = factory.OpenDatabaseContext();
        await database.SupportedLanguages.Where(language =>
            language.Code != "vi" && language.Code != "en" && language.Code != "fr" && language.Code != "ja")
            .ExecuteDeleteAsync();
        var vietnamese = await database.Translations.SingleAsync(t => t.PoiId == 1 && t.Language == "vi");
        var french = await database.Translations.SingleAsync(t => t.PoiId == 1 && t.Language == "fr");
        vietnamese.Text = vietnameseText;
        french.Text = frenchText;
        french.Language = " FR ";
        await database.SaveChangesAsync();
        await database.Translations.Where(t => t.PoiId == 1 && t.Language == "ja").ExecuteDeleteAsync();

        using var save = await admin.PostAsJsonAsync("/api/translation", new { poiId = 1, language = "en", text = englishText });
        Assert.Equal(HttpStatusCode.OK, save.StatusCode);
        var result = await save.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Contains("ngôn ngữ chưa có bản dịch", result.GetProperty("message").GetString());

        var translations = await database.Translations.AsNoTracking().Where(t => t.PoiId == 1)
            .ToDictionaryAsync(t => t.Language, t => t.Text);
        Assert.Equal(vietnameseText, translations["vi"]);
        Assert.Equal(frenchText, translations[" FR "]);
        Assert.DoesNotContain("fr", translations.Keys);
        Assert.Equal(englishText, translations["en"]);
        Assert.Equal("Automatic translation into ja", translations["ja"]);
        Assert.Equal("ja", Assert.Single(translatedLanguages));
    }

    [Theory]
    [InlineData("vi")]
    [InlineData(" \tVI ")]
    public async Task SavingVietnameseRefreshesExistingTranslationsAndFillsMissingOnes(string sourceLanguage)
    {
        const string sourceText = "Nội dung tiếng Việt đã sửa.";
        var calls = new List<(string Text, string Source, string Target)>();
        await using var factory = new ApiFactory();
        await using var host = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.AddSingleton<TranslateService>(new StubTranslator((text, source, target) =>
            {
                calls.Add((text, source, target));
                return Task.FromResult(($"Translation into {target}", true));
            }))));
        using var admin = host.CreateClient();
        await factory.AuthenticateAsAdminAsync(admin);
        await using var database = factory.OpenDatabaseContext();
        await database.SupportedLanguages.Where(l => l.Code != "vi" && l.Code != "en" && l.Code != "ja")
            .ExecuteDeleteAsync();
        await database.Translations.Where(t => t.PoiId == 1 && t.Language == "ja").ExecuteDeleteAsync();
        var original = await database.Translations.SingleAsync(t => t.PoiId == 1 && t.Language == "vi");
        original.Language = sourceLanguage;
        await database.SaveChangesAsync();

        using var save = await admin.PostAsJsonAsync("/api/translation", new { poiId = 1, language = sourceLanguage, text = sourceText });
        Assert.Equal(HttpStatusCode.OK, save.StatusCode);

        var translations = await database.Translations.AsNoTracking().Where(t => t.PoiId == 1).ToListAsync();
        var vietnamese = Assert.Single(translations, t => t.Language.Trim().Equals("vi", StringComparison.OrdinalIgnoreCase));
        Assert.Equal(original.Id, vietnamese.Id);
        Assert.Equal("vi", vietnamese.Language);
        Assert.Equal(sourceText, vietnamese.Text);
        Assert.Equal("Translation into en", Assert.Single(translations, t => t.Language == "en").Text);
        Assert.Equal("Translation into ja", Assert.Single(translations, t => t.Language == "ja").Text);
        Assert.Equal(new[] { (sourceText, "vi", "en"), (sourceText, "vi", "ja") }, calls.OrderBy(call => call.Target));

        var result = await save.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Contains("bản gốc tiếng Việt", result.GetProperty("message").GetString());
    }

    [Fact]
    public async Task SavingWithTranslateFalseOnlyStoresTheSourceText()
    {
        const string sourceText = "Chỉ lưu bản gốc, chưa dịch.";
        var calls = 0;
        await using var factory = new ApiFactory();
        await using var host = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.AddSingleton<TranslateService>(new StubTranslator((_, _, _) =>
            {
                calls++;
                return Task.FromResult(("Dịch tự động", true));
            }))));
        using var admin = host.CreateClient();
        await factory.AuthenticateAsAdminAsync(admin);
        await using var database = factory.OpenDatabaseContext();
        var english = (await database.Translations.AsNoTracking()
            .SingleAsync(t => t.PoiId == 1 && t.Language == "en")).Text;

        using var save = await admin.PostAsJsonAsync("/api/translation",
            new { poiId = 1, language = "vi", text = sourceText, translate = false });
        Assert.Equal(HttpStatusCode.OK, save.StatusCode);
        var result = await save.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Contains("Dịch lại", result.GetProperty("message").GetString());

        var translations = await database.Translations.AsNoTracking().Where(t => t.PoiId == 1)
            .ToDictionaryAsync(t => t.Language, t => t.Text);
        Assert.Equal(sourceText, translations["vi"]);
        Assert.Equal(english, translations["en"]);
        Assert.Equal(0, calls);
    }

    [Fact]
    public async Task TranslationFailureDoesNotReplaceAnExistingTranslationWithSourceText()
    {
        const string sourceText = "Nội dung nguồn mới.";
        using var handler = new TranslationFailureHandler();
        using var translationClient = new HttpClient(handler, disposeHandler: false);
        await using var factory = new ApiFactory();
        await using var host = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.AddSingleton<TranslateService>(new PartiallyFailingTranslator(translationClient))));
        using var admin = host.CreateClient();
        await factory.AuthenticateAsAdminAsync(admin);
        await using var database = factory.OpenDatabaseContext();
        await database.SupportedLanguages.Where(l => l.Code != "vi" && l.Code != "en" && l.Code != "fr" && l.Code != "ja" && l.Code != "ko")
            .ExecuteDeleteAsync();
        await database.Translations.Where(t => t.PoiId == 1 && t.Language == "ja").ExecuteDeleteAsync();
        var french = await database.Translations.AsNoTracking().SingleAsync(t => t.PoiId == 1 && t.Language == "fr");

        using var save = await admin.PostAsJsonAsync("/api/translation", new { poiId = 1, language = "vi", text = sourceText });
        Assert.Equal(HttpStatusCode.OK, save.StatusCode);

        var translations = await database.Translations.Where(t => t.PoiId == 1).ToDictionaryAsync(t => t.Language, t => t.Text);
        Assert.Equal(french.Text, translations["fr"]);
        Assert.Equal("Updated English narration.", translations["en"]);
        Assert.Equal(sourceText, translations["ja"]);
        Assert.Equal(sourceText, translations["ko"]);
        Assert.Equal(2, handler.Calls);
        var result = await save.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Contains("Đã tự dịch 2 ngôn ngữ", result.GetProperty("message").GetString());
        Assert.Contains("Không thể tự dịch 2 ngôn ngữ", result.GetProperty("message").GetString());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task VietnameseAutoTranslationPreservesAManualSaveInProgress(bool targetExists)
    {
        const string manualJapanese = "手動で編集した案内文。";
        var translationStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var finishTranslation = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var factory = new ApiFactory();
        await using var host = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.AddSingleton<TranslateService>(new StubTranslator(async (_, _, language) =>
            {
                if (language == "ja")
                {
                    translationStarted.SetResult();
                    await finishTranslation.Task;
                }

                return ($"Automatic translation into {language}", true);
            }))));
        using var admin = host.CreateClient();
        await factory.AuthenticateAsAdminAsync(admin);
        await using var database = factory.OpenDatabaseContext();
        await database.SupportedLanguages.Where(language => language.Code != "vi" && language.Code != "ja")
            .ExecuteDeleteAsync();
        var japanese = database.Translations.Where(t => t.PoiId == 1 && t.Language == "ja");
        if (!targetExists)
            await japanese.ExecuteDeleteAsync();

        var autoSave = admin.PostAsJsonAsync("/api/translation", new { poiId = 1, language = "vi", text = "Nội dung nguồn mới." });
        try
        {
            await translationStarted.Task.WaitAsync(TimeSpan.FromSeconds(10));
            using var manualSave = await admin.PostAsJsonAsync("/api/translation", new { poiId = 1, language = "ja", text = manualJapanese });
            Assert.Equal(HttpStatusCode.OK, manualSave.StatusCode);
        }
        finally
        {
            finishTranslation.TrySetResult();
        }

        using var result = await autoSave;
        Assert.Equal(HttpStatusCode.OK, result.StatusCode);
        Assert.Equal(manualJapanese, await japanese.Select(t => t.Text).SingleAsync());
        var response = await result.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Contains("Đã bỏ qua 1 ngôn ngữ", response.GetProperty("message").GetString());
    }

    [Fact]
    public async Task ANewVietnameseSaveSupersedesAnInFlightTranslation()
    {
        const string olderText = "Nội dung tiếng Việt cũ hơn.";
        const string newerText = "Nội dung tiếng Việt mới hơn.";
        var translationStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var finishTranslation = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var factory = new ApiFactory();
        await using var host = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.AddSingleton<TranslateService>(new StubTranslator(async (text, _, _) =>
            {
                if (text == olderText)
                {
                    translationStarted.SetResult();
                    await finishTranslation.Task;
                    return ("Outdated translation", true);
                }

                return (text, false);
            }))));
        using var admin = host.CreateClient();
        await factory.AuthenticateAsAdminAsync(admin);
        await using var database = factory.OpenDatabaseContext();
        await database.SupportedLanguages.Where(l => l.Code != "vi" && l.Code != "en").ExecuteDeleteAsync();
        var translations = database.Translations.AsNoTracking().Where(t => t.PoiId == 1);
        var englishText = await translations.Where(t => t.Language == "en").Select(t => t.Text).SingleAsync();

        var firstSave = admin.PostAsJsonAsync("/api/translation", new { poiId = 1, language = "vi", text = olderText });
        try
        {
            await translationStarted.Task.WaitAsync(TimeSpan.FromSeconds(10));
            using var secondSave = await admin.PostAsJsonAsync("/api/translation", new { poiId = 1, language = "vi", text = newerText });
            Assert.Equal(HttpStatusCode.OK, secondSave.StatusCode);
        }
        finally
        {
            finishTranslation.TrySetResult();
        }

        using var result = await firstSave;
        Assert.Equal(HttpStatusCode.OK, result.StatusCode);
        var saved = await translations.ToDictionaryAsync(t => t.Language, t => t.Text);
        Assert.Equal(newerText, saved["vi"]);
        Assert.Equal(englishText, saved["en"]);
    }

    [Fact]
    public async Task TtsSyncPreservesTextSavedAfterTheDashboardLoadedIt()
    {
        const string editedText = "Nội dung đã được sửa sau khi mở trang đồng bộ.";
        await using var factory = new ApiFactory();
        using var admin = factory.CreateClient();
        await factory.AuthenticateAsAdminAsync(admin);
        await using var database = factory.OpenDatabaseContext();
        await database.SupportedLanguages.Where(language => language.Code != "vi").ExecuteDeleteAsync();

        var dashboardTranslations = await admin.GetFromJsonAsync<JsonElement[]>("/api/translation/1");
        var dashboardVietnamese = Assert.Single(dashboardTranslations!, t => t.GetProperty("language").GetString() == "vi");
        var cachedText = dashboardVietnamese.GetProperty("text").GetString();

        using var edit = await admin.PostAsJsonAsync("/api/translation", new { poiId = 1, language = "vi", text = editedText });
        Assert.Equal(HttpStatusCode.OK, edit.StatusCode);
        using var sync = await admin.PostAsJsonAsync("/api/tts/generate", new { poiId = 1, language = "vi", text = cachedText });
        Assert.Equal(HttpStatusCode.OK, sync.StatusCode);

        var saved = await database.Translations.SingleAsync(t => t.PoiId == 1 && t.Language == "vi");
        Assert.Equal(editedText, saved.Text);
    }

    [Fact]
    public async Task TtsSyncCanStillCreateAMissingTranslation()
    {
        const string text = "Texte à synchroniser.";
        await using var factory = new ApiFactory();
        using var admin = factory.CreateClient();
        await factory.AuthenticateAsAdminAsync(admin);
        await using var database = factory.OpenDatabaseContext();
        await database.Translations.Where(t => t.PoiId == 1 && t.Language == "fr").ExecuteDeleteAsync();

        using var sync = await admin.PostAsJsonAsync("/api/tts/generate", new { poiId = 1, language = " FR ", text });
        Assert.Equal(HttpStatusCode.OK, sync.StatusCode);
        var result = await sync.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(JsonValueKind.Null, result.GetProperty("audioUrl").ValueKind);

        var saved = await database.Translations.SingleAsync(t => t.PoiId == 1 && t.Language == "fr");
        Assert.Equal(text, saved.Text);
    }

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

    private sealed class StubTranslator(Func<string, string, string, Task<(string, bool)>> translate)
        : TranslateService(NullLogger<TranslateService>.Instance)
    {
        public override Task<(string Text, bool Succeeded)> TranslateAsync(string text, string fromLang, string toLang) =>
            translate(text, fromLang, toLang);
    }

    private sealed class PartiallyFailingTranslator(HttpClient client)
        : TranslateService(NullLogger<TranslateService>.Instance, new GoogleTranslator(client))
    {
        public override Task<(string Text, bool Succeeded)> TranslateAsync(string text, string fromLang, string toLang) => toLang switch
        {
            "en" => Task.FromResult(("Updated English narration.", true)),
            "ko" => Task.FromResult((text, true)),
            _ => base.TranslateAsync(text, fromLang, toLang)
        };
    }

    private sealed class TranslationFailureHandler : HttpMessageHandler
    {
        public int Calls { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Calls++;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));
        }
    }
}
