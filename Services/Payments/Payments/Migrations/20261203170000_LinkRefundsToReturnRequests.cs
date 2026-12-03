using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OnlineShop.Services.Payments.Migrations;

public partial class LinkRefundsToReturnRequests : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<Guid>(
            name: "ReturnRequestId",
            schema: "Payments",
            table: "Refunds",
            type: "uniqueidentifier",
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_Refunds_ReturnRequestId",
            schema: "Payments",
            table: "Refunds",
            column: "ReturnRequestId",
            unique: true,
            filter: "[ReturnRequestId] IS NOT NULL");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(name: "IX_Refunds_ReturnRequestId", schema: "Payments", table: "Refunds");
        migrationBuilder.DropColumn(name: "ReturnRequestId", schema: "Payments", table: "Refunds");
    }
}
