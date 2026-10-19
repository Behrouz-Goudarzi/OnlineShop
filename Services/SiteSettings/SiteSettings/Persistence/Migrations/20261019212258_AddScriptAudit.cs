using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OnlineShop.Services.SiteSettings.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddScriptAudit : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ScriptsUpdatedAt",
                table: "Settings",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ScriptsUpdatedByUserId",
                table: "Settings",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.UpdateData(
                table: "Settings",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0000-000000000001"),
                columns: new[] { "ScriptsUpdatedAt", "ScriptsUpdatedByUserId" },
                values: new object[] { null, null });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ScriptsUpdatedAt",
                table: "Settings");

            migrationBuilder.DropColumn(
                name: "ScriptsUpdatedByUserId",
                table: "Settings");
        }
    }
}
