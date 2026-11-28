using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OnlineShop.Services.Shipping.Migrations
{
    /// <inheritdoc />
    public partial class AddDeliverySlotLoads : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "DeliverySlotLoads",
                schema: "Shipping",
                columns: table => new
                {
                    SlotId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Date = table.Column<DateOnly>(type: "date", nullable: false),
                    Capacity = table.Column<int>(type: "int", nullable: false),
                    Reserved = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DeliverySlotLoads", x => new { x.SlotId, x.Date });
                });

            migrationBuilder.CreateIndex(
                name: "IX_DeliverySlotLoads_Date_SlotId",
                schema: "Shipping",
                table: "DeliverySlotLoads",
                columns: new[] { "Date", "SlotId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DeliverySlotLoads",
                schema: "Shipping");
        }
    }
}
