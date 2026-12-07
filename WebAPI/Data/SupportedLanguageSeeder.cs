using Microsoft.EntityFrameworkCore;

namespace WebAPI.Data;

internal static class SupportedLanguageSeeder
{
    public static void Seed(AppDbContext db)
    {
        using var transaction = db.Database.BeginTransaction();

        if (db.SupportedLanguages.Any())
            return;

        db.SupportedLanguages.AddRange(
            new SupportedLanguage { Code = "vi", Name = "Tiếng Việt", VoiceName = "vi-VN-Standard-A" },
            new SupportedLanguage { Code = "en", Name = "English", VoiceName = "en-US-Wavenet-A" },
            new SupportedLanguage { Code = "zh", Name = "中文", VoiceName = "cmn-CN-Wavenet-B" },
            new SupportedLanguage { Code = "ko", Name = "한국어", VoiceName = "ko-KR-Wavenet-A" },
            new SupportedLanguage { Code = "ja", Name = "日本語", VoiceName = "ja-JP-Wavenet-A" },
            new SupportedLanguage { Code = "fr", Name = "Français", VoiceName = "fr-FR-Wavenet-D" });

        db.SaveChanges();
        transaction.Commit();
    }
}
