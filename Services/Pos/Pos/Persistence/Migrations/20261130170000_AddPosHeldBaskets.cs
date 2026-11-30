using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace OnlineShop.Services.Pos.Persistence.Migrations;

[DbContext(typeof(PosDbContext))]
[Migration("20261130170000_AddPosHeldBaskets")]
public sealed class AddPosHeldBaskets : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "PosHeldBaskets",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                ShiftId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                TerminalId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                CashierId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                HeldAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                ResumedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                Version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_PosHeldBaskets", x => x.Id);
                table.ForeignKey("FK_PosHeldBaskets_CashierShifts_ShiftId", x => x.ShiftId, "CashierShifts", "Id", onDelete: ReferentialAction.Restrict);
                table.ForeignKey("FK_PosHeldBaskets_PosTerminals_TerminalId", x => x.TerminalId, "PosTerminals", "Id", onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "PosHeldBasketLines",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                ProductId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                Sku = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                Barcode = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                SalesUnit = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                PricePerUnit = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                MinimumQuantity = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                OrderIncrement = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                Quantity = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                HeldBasketId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_PosHeldBasketLines", x => x.Id);
                table.ForeignKey("FK_PosHeldBasketLines_PosHeldBaskets_HeldBasketId", x => x.HeldBasketId, "PosHeldBaskets", "Id", onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex("IX_PosHeldBaskets_ShiftId_ResumedAt", "PosHeldBaskets", new[] { "ShiftId", "ResumedAt" });
        migrationBuilder.CreateIndex("IX_PosHeldBaskets_TerminalId", "PosHeldBaskets", "TerminalId");
        migrationBuilder.CreateIndex("IX_PosHeldBasketLines_HeldBasketId", "PosHeldBasketLines", "HeldBasketId");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable("PosHeldBasketLines");
        migrationBuilder.DropTable("PosHeldBaskets");
    }
}
