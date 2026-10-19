using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OnlineShop.Services.Content.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPagePlacements : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsFeatured",
                table: "Pages",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "Placement",
                table: "Pages",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<Guid>(
                name: "ProductId",
                table: "Pages",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SortOrder",
                table: "Pages",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_Pages_Placement_ProductId_Status",
                table: "Pages",
                columns: new[] { "Placement", "ProductId", "Status" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Pages_Placement_ProductId_Status",
                table: "Pages");

            migrationBuilder.DropColumn(
                name: "IsFeatured",
                table: "Pages");

            migrationBuilder.DropColumn(
                name: "Placement",
                table: "Pages");

            migrationBuilder.DropColumn(
                name: "ProductId",
                table: "Pages");

            migrationBuilder.DropColumn(
                name: "SortOrder",
                table: "Pages");
        }
    }
}
