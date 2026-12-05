using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OnlineShop.Services.Payments.Migrations
{
    /// <inheritdoc />
    public partial class AddPaymentStartIdempotencyKey : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "IdempotencyKey",
                schema: "Payments",
                table: "PaymentStartAttempts",
                type: "nvarchar(128)",
                maxLength: 128,
                nullable: true,
                collation: "Latin1_General_100_BIN2");

            migrationBuilder.CreateIndex(
                name: "IX_PaymentStartAttempts_OrderId_IdempotencyKey",
                schema: "Payments",
                table: "PaymentStartAttempts",
                columns: new[] { "OrderId", "IdempotencyKey" },
                unique: true,
                filter: "[IdempotencyKey] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_PaymentStartAttempts_OrderId_IdempotencyKey",
                schema: "Payments",
                table: "PaymentStartAttempts");

            migrationBuilder.DropColumn(
                name: "IdempotencyKey",
                schema: "Payments",
                table: "PaymentStartAttempts");
        }
    }
}
