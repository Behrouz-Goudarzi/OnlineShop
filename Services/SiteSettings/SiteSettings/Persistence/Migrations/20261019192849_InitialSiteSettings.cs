using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OnlineShop.Services.SiteSettings.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialSiteSettings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Settings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SiteName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    SiteDescription = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    LogoUrl = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    FaviconUrl = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    DefaultTitle = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    DefaultMetaDescription = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    DefaultKeywords = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    CanonicalBaseUrl = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    OpenGraphImageUrl = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    TwitterHandle = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    InstagramUrl = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    TelegramUrl = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    SupportPhone = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    SupportEmail = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    Address = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    HeadScripts = table.Column<string>(type: "nvarchar(max)", maxLength: 20000, nullable: true),
                    BodyStartScripts = table.Column<string>(type: "nvarchar(max)", maxLength: 20000, nullable: true),
                    BodyEndScripts = table.Column<string>(type: "nvarchar(max)", maxLength: 20000, nullable: true),
                    MaintenanceMode = table.Column<bool>(type: "bit", nullable: false),
                    MaintenanceMessage = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Settings", x => x.Id);
                });

            migrationBuilder.InsertData(
                table: "Settings",
                columns: new[] { "Id", "Address", "BodyEndScripts", "BodyStartScripts", "CanonicalBaseUrl", "DefaultKeywords", "DefaultMetaDescription", "DefaultTitle", "FaviconUrl", "HeadScripts", "InstagramUrl", "LogoUrl", "MaintenanceMessage", "MaintenanceMode", "OpenGraphImageUrl", "SiteDescription", "SiteName", "SupportEmail", "SupportPhone", "TelegramUrl", "TwitterHandle", "UpdatedAt" },
                values: new object[] { new Guid("00000000-0000-0000-0000-000000000001"), null, null, null, null, null, null, "نوا استور", null, null, null, null, null, false, null, "فروشگاه آنلاین شما", "نوا استور", null, null, null, null, new DateTimeOffset(new DateTime(1970, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)) });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Settings");
        }
    }
}
