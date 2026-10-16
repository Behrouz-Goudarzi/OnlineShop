using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OnlineShop.Services.Inventory.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddStockLedgerDirection : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsInbound",
                schema: "Inventory",
                table: "StockLedgerEntries",
                type: "bit",
                nullable: false,
                defaultValue: false);

            // Existing ledger rows created by purchase receipts represent inbound stock.
            migrationBuilder.Sql("UPDATE [Inventory].[StockLedgerEntries] SET [IsInbound] = 1 WHERE [Kind] = 1");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsInbound",
                schema: "Inventory",
                table: "StockLedgerEntries");
        }
    }
}
