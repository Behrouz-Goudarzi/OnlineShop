using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace OnlineShop.Services.Pos.Persistence.Migrations;

[DbContext(typeof(PosDbContext))]
[Migration("20261130150000_AddPosSales")]
public sealed class AddPosSales : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<byte[]>(name: "Version", table: "CashierShifts", type: "rowversion", rowVersion: true, nullable: false);
        migrationBuilder.AddColumn<decimal>(name: "ExpectedCash", table: "CashierShifts", type: "decimal(18,2)", precision: 18, scale: 2, nullable: false, defaultValue: 0m);
        migrationBuilder.Sql("UPDATE [CashierShifts] SET [ExpectedCash] = [OpeningCash]");

        migrationBuilder.CreateTable(
            name: "PosReceiptSequences",
            columns: table => new
            {
                TerminalId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                NextNumber = table.Column<long>(type: "bigint", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_PosReceiptSequences", x => x.TerminalId);
                table.ForeignKey("FK_PosReceiptSequences_PosTerminals_TerminalId", x => x.TerminalId, "PosTerminals", "Id", onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "PosSales",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                ShiftId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                TerminalId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                CashierId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                IdempotencyKey = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false, collation: "Latin1_General_100_BIN2"),
                RequestFingerprint = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                ReceiptNumber = table.Column<long>(type: "bigint", nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                Total = table.Column<decimal>(type: "decimal(18,0)", precision: 18, scale: 0, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_PosSales", x => x.Id);
                table.ForeignKey("FK_PosSales_CashierShifts_ShiftId", x => x.ShiftId, "CashierShifts", "Id", onDelete: ReferentialAction.Restrict);
                table.ForeignKey("FK_PosSales_PosTerminals_TerminalId", x => x.TerminalId, "PosTerminals", "Id", onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "PosSaleLines",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                ProductId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                UnitPrice = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                Quantity = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                LineTotal = table.Column<decimal>(type: "decimal(18,0)", precision: 18, scale: 0, nullable: false),
                PosSaleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_PosSaleLines", x => x.Id);
                table.ForeignKey("FK_PosSaleLines_PosSales_PosSaleId", x => x.PosSaleId, "PosSales", "Id", onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "PosPayments",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Method = table.Column<int>(type: "int", nullable: false),
                Amount = table.Column<decimal>(type: "decimal(18,0)", precision: 18, scale: 0, nullable: false),
                PosSaleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_PosPayments", x => x.Id);
                table.ForeignKey("FK_PosPayments_PosSales_PosSaleId", x => x.PosSaleId, "PosSales", "Id", onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex("IX_PosPayments_PosSaleId", "PosPayments", "PosSaleId");
        migrationBuilder.CreateIndex("IX_PosSaleLines_PosSaleId", "PosSaleLines", "PosSaleId");
        migrationBuilder.CreateIndex("IX_PosSales_ShiftId", "PosSales", "ShiftId");
        migrationBuilder.CreateIndex("IX_PosSales_TerminalId_ReceiptNumber", "PosSales", new[] { "TerminalId", "ReceiptNumber" }, unique: true);
        migrationBuilder.CreateIndex("IX_PosSales_IdempotencyKey", "PosSales", "IdempotencyKey", unique: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable("PosPayments");
        migrationBuilder.DropTable("PosReceiptSequences");
        migrationBuilder.DropTable("PosSaleLines");
        migrationBuilder.DropTable("PosSales");
        migrationBuilder.DropColumn(name: "ExpectedCash", table: "CashierShifts");
        migrationBuilder.DropColumn(name: "Version", table: "CashierShifts");
    }
}
