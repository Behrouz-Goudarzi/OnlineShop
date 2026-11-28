using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OnlineShop.Services.Catalog.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddProductSeoAndSlugHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Brand",
                schema: "Catalog",
                table: "Products",
                type: "nvarchar(120)",
                maxLength: 120,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CanonicalUrl",
                schema: "Catalog",
                table: "Products",
                type: "nvarchar(400)",
                maxLength: 400,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SeoDescription",
                schema: "Catalog",
                table: "Products",
                type: "nvarchar(400)",
                maxLength: 400,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SeoTitle",
                schema: "Catalog",
                table: "Products",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Sku",
                schema: "Catalog",
                table: "Products",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Slug",
                schema: "Catalog",
                table: "Products",
                type: "nvarchar(220)",
                maxLength: 220,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateTable(
                name: "ProductSlugHistory",
                schema: "Catalog",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProductId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Slug = table.Column<string>(type: "nvarchar(220)", maxLength: 220, nullable: false),
                    RetiredAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CatalogProductId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductSlugHistory", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProductSlugHistory_Products_CatalogProductId",
                        column: x => x.CatalogProductId,
                        principalSchema: "Catalog",
                        principalTable: "Products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Products_Slug",
                schema: "Catalog",
                table: "Products",
                column: "Slug");

            migrationBuilder.CreateIndex(
                name: "IX_ProductSlugHistory_CatalogProductId",
                schema: "Catalog",
                table: "ProductSlugHistory",
                column: "CatalogProductId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductSlugHistory_Slug",
                schema: "Catalog",
                table: "ProductSlugHistory",
                column: "Slug",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ProductSlugHistory",
                schema: "Catalog");

            migrationBuilder.DropIndex(
                name: "IX_Products_Slug",
                schema: "Catalog",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "Brand",
                schema: "Catalog",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "CanonicalUrl",
                schema: "Catalog",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "SeoDescription",
                schema: "Catalog",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "SeoTitle",
                schema: "Catalog",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "Sku",
                schema: "Catalog",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "Slug",
                schema: "Catalog",
                table: "Products");
        }
    }
}
