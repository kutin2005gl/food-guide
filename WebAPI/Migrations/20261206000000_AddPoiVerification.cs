using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using WebAPI.Data;

namespace WebAPI.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20261206000000_AddPoiVerification")]
public sealed class AddPoiVerification : Migration
{
    private static readonly string[] TextColumns =
    [
        "Province", "Category", "Address", "OpeningHours", "SourceUrls",
        "Warnings", "DataSource", "ExternalKey", "VerifiedBy"
    ];

    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>("IsVerified", "Pois", type: "INTEGER", nullable: false, defaultValue: true);
        migrationBuilder.AddColumn<DateTime>("VerifiedAt", "Pois", type: "TEXT", nullable: true);
        foreach (var column in TextColumns)
            migrationBuilder.AddColumn<string>(column, "Pois", type: "TEXT", nullable: true);

        migrationBuilder.CreateIndex("IX_Pois_ExternalKey", "Pois", "ExternalKey",
            unique: true, filter: "\"ExternalKey\" IS NOT NULL");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex("IX_Pois_ExternalKey", "Pois");

        // SQLite supports dropping these columns directly, so the POI table keeps its foreign-key references.
        foreach (var column in TextColumns.Concat(["IsVerified", "VerifiedAt"]))
            migrationBuilder.Sql($"ALTER TABLE \"Pois\" DROP COLUMN \"{column}\";");
    }
}
