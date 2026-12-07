using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using WebAPI.Data;
using Xunit;

namespace WebAPI.Tests;

public sealed class LanguageNameTests
{
    private static readonly Dictionary<string, string> Expected = new()
    {
        ["vi"] = "Tiếng Việt", ["en"] = "English", ["zh"] = "中文",
        ["ko"] = "한국어", ["ja"] = "日本語", ["fr"] = "Français",
    };

    [Fact]
    public async Task NewDatabaseSeedsEachLanguageUnderItsOwnName()
    {
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        await using var db = factory.OpenDatabaseContext();

        var names = await db.SupportedLanguages.ToDictionaryAsync(l => l.Code, l => l.Name);
        Assert.Equal(Expected.OrderBy(p => p.Key), names.OrderBy(p => p.Key));
    }

    [Fact]
    public async Task ExistingDatabaseRenamesOldSeededNamesButKeepsHandEditedOnes()
    {
        await using var factory = new ApiFactory();
        await using (var before = factory.OpenDatabaseContext())
        {
            await before.GetService<IMigrator>().MigrateAsync("20261207000000_AddPoiParent");
            before.SupportedLanguages.AddRange(
                new SupportedLanguage { Code = "vi", Name = "Việt", VoiceName = "vi-VN-Standard-A" },
                new SupportedLanguage { Code = "en", Name = "Mỹ", VoiceName = "en-US-Wavenet-A" },
                new SupportedLanguage { Code = "zh", Name = "Trung", VoiceName = "cmn-CN-Wavenet-B" },
                new SupportedLanguage { Code = "ko", Name = "Hàn", VoiceName = "ko-KR-Wavenet-A" },
                new SupportedLanguage { Code = "ja", Name = "Nhật", VoiceName = "ja-JP-Wavenet-A" },
                new SupportedLanguage { Code = "fr", Name = "Tiếng Pháp", VoiceName = "fr-FR-Wavenet-D" });
            await before.SaveChangesAsync();
        }

        using var client = factory.CreateClient();
        await using var after = factory.OpenDatabaseContext();
        var names = await after.SupportedLanguages.ToDictionaryAsync(l => l.Code, l => l.Name);
        Assert.Equal("English", names["en"]);
        Assert.Equal("中文", names["zh"]);
        Assert.Equal("Tiếng Việt", names["vi"]);
        Assert.Equal("Tiếng Pháp", names["fr"]);
        Assert.Empty(await after.Database.GetPendingMigrationsAsync());
    }
}
