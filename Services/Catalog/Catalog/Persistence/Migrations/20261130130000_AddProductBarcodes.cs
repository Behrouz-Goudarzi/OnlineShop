using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace OnlineShop.Services.Catalog.Persistence.Migrations;

[DbContext(typeof(CatalogDbContext))]
[Migration("20261130130000_AddProductBarcodes")]
public sealed class AddProductBarcodes : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "ProductBarcodes",
            schema: "Catalog",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                ProductId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Code = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false, collation: "Latin1_General_100_BIN2"),
                Format = table.Column<int>(type: "int", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ProductBarcodes", x => x.Id);
                table.ForeignKey("FK_ProductBarcodes_Products_ProductId", x => x.ProductId,
                    principalSchema: "Catalog", principalTable: "Products", principalColumn: "Id", onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex("IX_ProductBarcodes_Code", "ProductBarcodes", "Code", schema: "Catalog", unique: true);
        migrationBuilder.CreateIndex("IX_ProductBarcodes_ProductId", "ProductBarcodes", "ProductId", schema: "Catalog");
    }

    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.DropTable(name: "ProductBarcodes", schema: "Catalog");
}
