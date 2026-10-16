using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OnlineShop.Services.Engagement.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RichEngagementDomain : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropPrimaryKey(
                name: "PK_Favorites",
                table: "Favorites");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Comments",
                table: "Comments");

            migrationBuilder.EnsureSchema(
                name: "Engagement");

            migrationBuilder.RenameTable(
                name: "Favorites",
                newName: "CustomerFavorites",
                newSchema: "Engagement");

            migrationBuilder.RenameTable(
                name: "Comments",
                newName: "ProductComments",
                newSchema: "Engagement");

            migrationBuilder.RenameIndex(
                name: "IX_Favorites_UserId_ProductId",
                schema: "Engagement",
                table: "CustomerFavorites",
                newName: "IX_CustomerFavorites_UserId_ProductId");

            migrationBuilder.RenameIndex(
                name: "IX_Comments_ProductId_IsApproved_CreatedAt",
                schema: "Engagement",
                table: "ProductComments",
                newName: "IX_ProductComments_ProductId_IsApproved_CreatedAt");

            migrationBuilder.AddPrimaryKey(
                name: "PK_CustomerFavorites",
                schema: "Engagement",
                table: "CustomerFavorites",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_ProductComments",
                schema: "Engagement",
                table: "ProductComments",
                column: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropPrimaryKey(
                name: "PK_ProductComments",
                schema: "Engagement",
                table: "ProductComments");

            migrationBuilder.DropPrimaryKey(
                name: "PK_CustomerFavorites",
                schema: "Engagement",
                table: "CustomerFavorites");

            migrationBuilder.RenameTable(
                name: "ProductComments",
                schema: "Engagement",
                newName: "Comments");

            migrationBuilder.RenameTable(
                name: "CustomerFavorites",
                schema: "Engagement",
                newName: "Favorites");

            migrationBuilder.RenameIndex(
                name: "IX_ProductComments_ProductId_IsApproved_CreatedAt",
                table: "Comments",
                newName: "IX_Comments_ProductId_IsApproved_CreatedAt");

            migrationBuilder.RenameIndex(
                name: "IX_CustomerFavorites_UserId_ProductId",
                table: "Favorites",
                newName: "IX_Favorites_UserId_ProductId");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Comments",
                table: "Comments",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Favorites",
                table: "Favorites",
                column: "Id");
        }
    }
}
