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
            new SupportedLanguage { Code = "vi", Name = "Việt", VoiceName = "vi-VN-Standard-A" },
            new SupportedLanguage { Code = "en", Name = "Mỹ", VoiceName = "en-US-Wavenet-A" },
            new SupportedLanguage { Code = "zh", Name = "Trung", VoiceName = "cmn-CN-Wavenet-B" },
            new SupportedLanguage { Code = "ko", Name = "Hàn", VoiceName = "ko-KR-Wavenet-A" },
            new SupportedLanguage { Code = "ja", Name = "Nhật", VoiceName = "ja-JP-Wavenet-A" },
            new SupportedLanguage { Code = "fr", Name = "Pháp", VoiceName = "fr-FR-Wavenet-D" });

        db.SaveChanges();
        transaction.Commit();
    }
}
