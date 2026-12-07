using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using WebAPI.Data;

namespace WebAPI.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20261202000000_RemoveModelManagedDemoPois")]
public sealed class RemoveModelManagedDemoPois : Migration
{
    // Preserve existing POIs and translations when handing seed ownership to the runtime.
    protected override void Up(MigrationBuilder migrationBuilder) { }

    protected override void Down(MigrationBuilder migrationBuilder) { }
}
