using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OnlineShop.Services.SiteSettings.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddStorefrontHeroAndTrustBadge : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "HeroEyebrow",
                table: "Settings",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "HeroImageUrl",
                table: "Settings",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "HeroSubtitle",
                table: "Settings",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "HeroTitle",
                table: "Settings",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "TrustBadgeEnabled",
                table: "Settings",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "TrustBadgeScriptUrl",
                table: "Settings",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.UpdateData(
                table: "Settings",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0000-000000000001"),
                columns: new[] { "HeroEyebrow", "HeroImageUrl", "HeroSubtitle", "HeroTitle", "TrustBadgeScriptUrl" },
                values: new object[] { null, null, null, null, null });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "HeroEyebrow",
                table: "Settings");

            migrationBuilder.DropColumn(
                name: "HeroImageUrl",
                table: "Settings");

            migrationBuilder.DropColumn(
                name: "HeroSubtitle",
                table: "Settings");

            migrationBuilder.DropColumn(
                name: "HeroTitle",
                table: "Settings");

            migrationBuilder.DropColumn(
                name: "TrustBadgeEnabled",
                table: "Settings");

            migrationBuilder.DropColumn(
                name: "TrustBadgeScriptUrl",
                table: "Settings");
        }
    }
}
