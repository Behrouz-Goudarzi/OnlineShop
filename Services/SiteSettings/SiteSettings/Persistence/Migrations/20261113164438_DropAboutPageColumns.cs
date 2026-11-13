using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OnlineShop.Services.SiteSettings.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class DropAboutPageColumns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AboutPageContent",
                table: "Settings");

            migrationBuilder.DropColumn(
                name: "AboutPageTitle",
                table: "Settings");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AboutPageContent",
                table: "Settings",
                type: "nvarchar(max)",
                maxLength: 20000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AboutPageTitle",
                table: "Settings",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.UpdateData(
                table: "Settings",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0000-000000000001"),
                columns: new[] { "AboutPageContent", "AboutPageTitle" },
                values: new object[] { "<p>این متن جایگزین است و باید از طریق تنظیمات سایت ویرایش شود.</p>\n<p>در این بخش داستان فروشگاه، ارزش‌ها و تیم ما را معرفی می‌کنیم.</p>", "درباره ما" });
        }
    }
}
