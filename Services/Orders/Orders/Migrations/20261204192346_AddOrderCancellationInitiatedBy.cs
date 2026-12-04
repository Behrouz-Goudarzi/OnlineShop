using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OnlineShop.Services.Orders.Migrations
{
    /// <inheritdoc />
    public partial class AddOrderCancellationInitiatedBy : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "InitiatedByUserId",
                schema: "Orders",
                table: "OrderCancellationOperations",
                type: "uniqueidentifier",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "InitiatedByUserId",
                schema: "Orders",
                table: "OrderCancellationOperations");
        }
    }
}
