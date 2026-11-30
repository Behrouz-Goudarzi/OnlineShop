using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace OnlineShop.Services.Pos.Persistence.Migrations;

[DbContext(typeof(PosDbContext))]
[Migration("20261130180000_AddPosSaleVoid")]
public sealed class AddPosSaleVoid : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTimeOffset>(name: "VoidedAt", table: "PosSales", type: "datetimeoffset", nullable: true);
        migrationBuilder.AddColumn<string>(name: "VoidedBy", table: "PosSales", type: "nvarchar(450)", maxLength: 450, nullable: true);
        migrationBuilder.AddColumn<string>(name: "VoidReason", table: "PosSales", type: "nvarchar(500)", maxLength: 500, nullable: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "VoidedAt", table: "PosSales");
        migrationBuilder.DropColumn(name: "VoidedBy", table: "PosSales");
        migrationBuilder.DropColumn(name: "VoidReason", table: "PosSales");
    }
}
