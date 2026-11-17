using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OnlineShop.Services.Catalog.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ClearCatalogData : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Removes every catalog category and product, including the rows inserted by the retired
            // SeedGroceryCatalog migration. Child tables are cleared first so the result does not
            // depend on database cascade settings.
            migrationBuilder.Sql("DELETE FROM [Catalog].[ProductQuantityDiscountTiers];");
            migrationBuilder.Sql("DELETE FROM [Catalog].[ProductTags];");
            migrationBuilder.Sql("DELETE FROM [Catalog].[RelatedProducts];");
            migrationBuilder.Sql("DELETE FROM [Catalog].[ProductDiscountPolicies];");
            migrationBuilder.Sql("DELETE FROM [Catalog].[ProductPriceHistory];");
            migrationBuilder.Sql("DELETE FROM [Catalog].[ProductBundleItems];");
            migrationBuilder.Sql("DELETE FROM [Catalog].[ProductImages];");
            migrationBuilder.Sql("DELETE FROM [Catalog].[Products];");
            migrationBuilder.Sql("DELETE FROM [Catalog].[Categories];");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Deleted catalog data cannot be restored by a migration.
        }
    }
}
