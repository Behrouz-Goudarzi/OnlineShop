using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OnlineShop.Services.Orders.Migrations
{
    /// <inheritdoc />
    public partial class AddCancellationRestockWorkerState : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "AttemptCount",
                schema: "Orders",
                table: "OrderCancellationOperations",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "BlockedAt",
                schema: "Orders",
                table: "OrderCancellationOperations",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "CreatedAt",
                schema: "Orders",
                table: "OrderCancellationOperations",
                type: "datetimeoffset",
                nullable: false,
                defaultValueSql: "GETUTCDATE()");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "NextAttemptAt",
                schema: "Orders",
                table: "OrderCancellationOperations",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_OrderCancellationOperations_InventoryRestockConfirmedAt_BlockedAt_NextAttemptAt",
                schema: "Orders",
                table: "OrderCancellationOperations",
                columns: new[] { "InventoryRestockConfirmedAt", "BlockedAt", "NextAttemptAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_OrderCancellationOperations_InventoryRestockConfirmedAt_BlockedAt_NextAttemptAt",
                schema: "Orders",
                table: "OrderCancellationOperations");

            migrationBuilder.DropColumn(
                name: "AttemptCount",
                schema: "Orders",
                table: "OrderCancellationOperations");

            migrationBuilder.DropColumn(
                name: "BlockedAt",
                schema: "Orders",
                table: "OrderCancellationOperations");

            migrationBuilder.DropColumn(
                name: "CreatedAt",
                schema: "Orders",
                table: "OrderCancellationOperations");

            migrationBuilder.DropColumn(
                name: "NextAttemptAt",
                schema: "Orders",
                table: "OrderCancellationOperations");
        }
    }
}
