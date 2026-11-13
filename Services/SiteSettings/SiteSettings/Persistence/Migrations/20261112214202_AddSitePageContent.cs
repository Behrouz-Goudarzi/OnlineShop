using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OnlineShop.Services.SiteSettings.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSitePageContent : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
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

            migrationBuilder.AddColumn<string>(
                name: "ContactPageContent",
                table: "Settings",
                type: "nvarchar(max)",
                maxLength: 20000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ContactPageTitle",
                table: "Settings",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RulesPageContent",
                table: "Settings",
                type: "nvarchar(max)",
                maxLength: 20000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RulesPageTitle",
                table: "Settings",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.UpdateData(
                table: "Settings",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0000-000000000001"),
                columns: new[] { "AboutPageContent", "AboutPageTitle", "ContactPageContent", "ContactPageTitle", "DefaultTitle", "RulesPageContent", "RulesPageTitle", "SiteName" },
                values: new object[] { "<p>این متن جایگزین است و باید از طریق تنظیمات سایت ویرایش شود.</p>\n<p>در این بخش داستان فروشگاه، ارزش‌ها و تیم ما را معرفی می‌کنیم.</p>", "درباره ما", "<p>این متن جایگزین است و باید از طریق تنظیمات سایت ویرایش شود.</p>\n<p>برای ارتباط با پشتیبانی از راه‌های ارتباطی اعلام‌شده در همین صفحه استفاده کنید.</p>", "تماس با ما", "فروشگاه حبوتئین", "<p>این متن جایگزین است و باید از طریق تنظیمات سایت ویرایش شود.</p>\n<ul>\n<li>شرایط ثبت سفارش و پرداخت در این بخش نوشته می‌شود.</li>\n<li>شرایط ارسال و بازگشت کالا در این بخش نوشته می‌شود.</li>\n</ul>", "قوانین و مقررات", "فروشگاه حبوتئین" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AboutPageContent",
                table: "Settings");

            migrationBuilder.DropColumn(
                name: "AboutPageTitle",
                table: "Settings");

            migrationBuilder.DropColumn(
                name: "ContactPageContent",
                table: "Settings");

            migrationBuilder.DropColumn(
                name: "ContactPageTitle",
                table: "Settings");

            migrationBuilder.DropColumn(
                name: "RulesPageContent",
                table: "Settings");

            migrationBuilder.DropColumn(
                name: "RulesPageTitle",
                table: "Settings");

            migrationBuilder.UpdateData(
                table: "Settings",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0000-000000000001"),
                columns: new[] { "DefaultTitle", "SiteName" },
                values: new object[] { "نوا استور", "نوا استور" });
        }
    }
}
