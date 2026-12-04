using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OnlineShop.Services.Inventory.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCancellationRestockReceipts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CancellationRestockReceipts",
                schema: "Inventory",
                columns: table => new
                {
                    OperationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Fingerprint = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CancellationRestockReceipts", x => x.OperationId);
                });

            migrationBuilder.CreateTable(
                name: "CancellationRestockReceiptLines",
                schema: "Inventory",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OperationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProductId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Quantity = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CancellationRestockReceiptLines", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CancellationRestockReceiptLines_CancellationRestockReceipts_OperationId",
                        column: x => x.OperationId,
                        principalSchema: "Inventory",
                        principalTable: "CancellationRestockReceipts",
                        principalColumn: "OperationId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CancellationRestockReceiptLines_OperationId_ProductId",
                schema: "Inventory",
                table: "CancellationRestockReceiptLines",
                columns: new[] { "OperationId", "ProductId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CancellationRestockReceiptLines",
                schema: "Inventory");

            migrationBuilder.DropTable(
                name: "CancellationRestockReceipts",
                schema: "Inventory");
        }
    }
}
