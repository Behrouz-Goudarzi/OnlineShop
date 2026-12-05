using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OnlineShop.Services.Payments.Migrations
{
    /// <inheritdoc />
    public partial class AddPaymentVerificationRetryState : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "CompletedVerificationRetries",
                schema: "Payments",
                table: "PaymentTransactions",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "NextVerificationAtUtc",
                schema: "Payments",
                table: "PaymentTransactions",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "RequiresManualVerification",
                schema: "Payments",
                table: "PaymentTransactions",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CompletedVerificationRetries",
                schema: "Payments",
                table: "PaymentTransactions");

            migrationBuilder.DropColumn(
                name: "NextVerificationAtUtc",
                schema: "Payments",
                table: "PaymentTransactions");

            migrationBuilder.DropColumn(
                name: "RequiresManualVerification",
                schema: "Payments",
                table: "PaymentTransactions");
        }
    }
}
