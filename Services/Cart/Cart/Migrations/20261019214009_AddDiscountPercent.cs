using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OnlineShop.Services.Cart.Migrations
{
    /// <inheritdoc />
    public partial class AddDiscountPercent : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "DiscountPercent",
                schema: "Cart",
                table: "CartLines",
                type: "decimal(5,2)",
                precision: 5,
                scale: 2,
                nullable: false,
                defaultValue: 0m);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DiscountPercent",
                schema: "Cart",
                table: "CartLines");
        }
    }
}
