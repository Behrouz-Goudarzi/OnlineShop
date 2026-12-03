using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using OnlineShop.Services.Payments.Persistence;

#nullable disable

namespace OnlineShop.Services.Payments.Migrations;

[DbContext(typeof(PaymentsDbContext))]
[Migration("20261203163000_AddPaymentStartAttempts")]
public partial class AddPaymentStartAttempts : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "PaymentStartAttempts",
            schema: "Payments",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                OrderId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                ChannelId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                Currency = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                Status = table.Column<int>(type: "int", nullable: false),
                GatewayToken = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                RedirectUrl = table.Column<string>(type: "nvarchar(2048)", maxLength: 2048, nullable: true),
                CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
            },
            constraints: table => table.PrimaryKey("PK_PaymentStartAttempts", x => x.Id));

        migrationBuilder.CreateIndex(
            name: "IX_PaymentStartAttempts_OrderId",
            schema: "Payments",
            table: "PaymentStartAttempts",
            column: "OrderId",
            unique: true,
            filter: "[Status] IN (1, 2, 3)");
    }

    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.DropTable(name: "PaymentStartAttempts", schema: "Payments");
}
