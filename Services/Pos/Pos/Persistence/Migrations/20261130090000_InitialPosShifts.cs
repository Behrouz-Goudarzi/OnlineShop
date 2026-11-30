using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace OnlineShop.Services.Pos.Persistence.Migrations;

[DbContext(typeof(PosDbContext))]
[Migration("20261130090000_InitialPosShifts")]
public sealed class InitialPosShifts : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "CashierShifts",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                TerminalId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                CashierId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                OpeningCash = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                ClosingCash = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                CashDifference = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                OpenedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                ClosedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
            },
            constraints: table => table.PrimaryKey("PK_CashierShifts", x => x.Id));

        migrationBuilder.CreateIndex("IX_CashierShifts_TerminalId", "CashierShifts", "TerminalId");
        migrationBuilder.CreateIndex("IX_CashierShifts_TerminalId_Active", "CashierShifts", "TerminalId", unique: true,
            filter: "[ClosedAt] IS NULL");
    }

    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.DropTable("CashierShifts");
}
