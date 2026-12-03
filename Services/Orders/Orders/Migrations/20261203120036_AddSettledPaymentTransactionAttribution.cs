using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OnlineShop.Services.Orders.Migrations
{
    /// <inheritdoc />
    public partial class AddSettledPaymentTransactionAttribution : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "SettledPaymentTransactionId",
                schema: "Orders",
                table: "Orders",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Orders_SettledPaymentTransactionId",
                schema: "Orders",
                table: "Orders",
                column: "SettledPaymentTransactionId",
                unique: true,
                filter: "[SettledPaymentTransactionId] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Orders_SettledPaymentTransactionId",
                schema: "Orders",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "SettledPaymentTransactionId",
                schema: "Orders",
                table: "Orders");
        }
    }
}
