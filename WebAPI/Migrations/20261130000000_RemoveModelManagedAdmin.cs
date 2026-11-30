using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using WebAPI.Data;

namespace WebAPI.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20261130000000_RemoveModelManagedAdmin")]
public partial class RemoveModelManagedAdmin : Migration
{
    // Startup seeding owns the admin account. Preserve all existing rows in both directions.
    protected override void Up(MigrationBuilder migrationBuilder) { }

    protected override void Down(MigrationBuilder migrationBuilder) { }
}
