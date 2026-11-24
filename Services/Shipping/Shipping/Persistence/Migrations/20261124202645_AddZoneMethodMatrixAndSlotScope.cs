using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OnlineShop.Services.Shipping.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddZoneMethodMatrixAndSlotScope : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "MethodId",
                schema: "Shipping",
                table: "DeliverySlots",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ZoneId",
                schema: "Shipping",
                table: "DeliverySlots",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ShippingZoneMethods",
                schema: "Shipping",
                columns: table => new
                {
                    ZoneId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MethodId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ShippingZoneMethods", x => new { x.ZoneId, x.MethodId });
                    table.ForeignKey(
                        name: "FK_ShippingZoneMethods_ShippingMethods_MethodId",
                        column: x => x.MethodId,
                        principalSchema: "Shipping",
                        principalTable: "ShippingMethods",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ShippingZoneMethods_ShippingZones_ZoneId",
                        column: x => x.ZoneId,
                        principalSchema: "Shipping",
                        principalTable: "ShippingZones",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            // Existing installations allowed every active method in every zone; keep that behaviour
            // until an administrator narrows the matrix in the back office.
            migrationBuilder.Sql(@"
                INSERT INTO [Shipping].[ShippingZoneMethods] ([ZoneId], [MethodId])
                SELECT z.[Id], m.[Id]
                FROM [Shipping].[ShippingZones] AS z
                CROSS JOIN [Shipping].[ShippingMethods] AS m
                WHERE NOT EXISTS (
                    SELECT 1 FROM [Shipping].[ShippingZoneMethods] AS link
                    WHERE link.[ZoneId] = z.[Id] AND link.[MethodId] = m.[Id]);
                ");

            migrationBuilder.CreateIndex(
                name: "IX_DeliverySlots_ZoneId_MethodId",
                schema: "Shipping",
                table: "DeliverySlots",
                columns: new[] { "ZoneId", "MethodId" });

            migrationBuilder.CreateIndex(
                name: "IX_ShippingZoneMethods_MethodId",
                schema: "Shipping",
                table: "ShippingZoneMethods",
                column: "MethodId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ShippingZoneMethods",
                schema: "Shipping");

            migrationBuilder.DropIndex(
                name: "IX_DeliverySlots_ZoneId_MethodId",
                schema: "Shipping",
                table: "DeliverySlots");

            migrationBuilder.DropColumn(
                name: "MethodId",
                schema: "Shipping",
                table: "DeliverySlots");

            migrationBuilder.DropColumn(
                name: "ZoneId",
                schema: "Shipping",
                table: "DeliverySlots");
        }
    }
}
