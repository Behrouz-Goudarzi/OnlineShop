using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OnlineShop.Services.Loyalty.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AttributePaymentRefundWalletCredits : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Currency",
                schema: "Loyalty",
                table: "WalletTransactions",
                type: "nvarchar(8)",
                maxLength: 8,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "PaymentRefundAmount",
                schema: "Loyalty",
                table: "WalletTransactions",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PaymentRefundCurrency",
                schema: "Loyalty",
                table: "WalletTransactions",
                type: "nvarchar(8)",
                maxLength: 8,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "PaymentRefundId",
                schema: "Loyalty",
                table: "WalletTransactions",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_WalletTransactions_PaymentRefundId",
                schema: "Loyalty",
                table: "WalletTransactions",
                column: "PaymentRefundId",
                unique: true,
                filter: "[PaymentRefundId] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_WalletTransactions_PaymentRefundId",
                schema: "Loyalty",
                table: "WalletTransactions");

            migrationBuilder.DropColumn(
                name: "Currency",
                schema: "Loyalty",
                table: "WalletTransactions");

            migrationBuilder.DropColumn(
                name: "PaymentRefundAmount",
                schema: "Loyalty",
                table: "WalletTransactions");

            migrationBuilder.DropColumn(
                name: "PaymentRefundCurrency",
                schema: "Loyalty",
                table: "WalletTransactions");

            migrationBuilder.DropColumn(
                name: "PaymentRefundId",
                schema: "Loyalty",
                table: "WalletTransactions");
        }
    }
}
