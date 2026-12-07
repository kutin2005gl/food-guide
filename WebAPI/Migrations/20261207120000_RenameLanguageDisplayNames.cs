using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using WebAPI.Data;

namespace WebAPI.Migrations;

/// <summary>
/// Data-only: language display names become each language's own name ("English", "中文"...), as in the admin mockup.
/// Only rows that still hold the old seeded name change, so a name an admin edited by hand is kept.
/// </summary>
[DbContext(typeof(AppDbContext))]
[Migration("20261207120000_RenameLanguageDisplayNames")]
public sealed class RenameLanguageDisplayNames : Migration
{
    private static readonly (string Code, string OldName, string NewName)[] Names =
    [
        ("vi", "Việt", "Tiếng Việt"),
        ("en", "Mỹ", "English"),
        ("zh", "Trung", "中文"),
        ("ko", "Hàn", "한국어"),
        ("ja", "Nhật", "日本語"),
        ("fr", "Pháp", "Français"),
    ];

    protected override void Up(MigrationBuilder migrationBuilder)
    {
        foreach (var (code, oldName, newName) in Names)
            migrationBuilder.Sql(Rename(code, oldName, newName));
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        foreach (var (code, oldName, newName) in Names)
            migrationBuilder.Sql(Rename(code, newName, oldName));
    }

    private static string Rename(string code, string from, string to) =>
        $"UPDATE \"SupportedLanguages\" SET \"Name\" = '{to}' WHERE \"Code\" = '{code}' AND \"Name\" = '{from}';";
}
