using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using WebAPI.Data;

namespace WebAPI.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20261207000000_AddPoiParent")]
public sealed class AddPoiParent : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // SQLite can add a nullable self-referencing column in place, so the POI table is not rebuilt
        // (a rebuild would drop the foreign keys that Translations, AudioFiles and TourPois hold on it).
        migrationBuilder.Sql("ALTER TABLE \"Pois\" ADD COLUMN \"ParentPoiId\" INTEGER NULL REFERENCES \"Pois\" (\"Id\") ON DELETE RESTRICT;");
        migrationBuilder.CreateIndex("IX_Pois_ParentPoiId", "Pois", "ParentPoiId");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex("IX_Pois_ParentPoiId", "Pois");
        migrationBuilder.Sql("ALTER TABLE \"Pois\" DROP COLUMN \"ParentPoiId\";");
    }
}
