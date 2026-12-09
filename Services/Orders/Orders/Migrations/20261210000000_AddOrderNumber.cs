using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using OnlineShop.Services.Orders.Persistence;

#nullable disable

namespace OnlineShop.Services.Orders.Migrations;

[DbContext(typeof(OrdersDbContext))]
[Migration("20261210000000_AddOrderNumber")]
public partial class AddOrderNumber : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateSequence<long>(
            name: "OrderNumberSequence", schema: "Orders", startValue: 100001L, incrementBy: 1);

        migrationBuilder.AddColumn<long>(
            name: "OrderNumber", schema: "Orders", table: "Orders", type: "bigint", nullable: true);

        migrationBuilder.Sql("UPDATE [Orders].[Orders] SET [OrderNumber] = NEXT VALUE FOR [Orders].[OrderNumberSequence];");

        migrationBuilder.AlterColumn<long>(
            name: "OrderNumber", schema: "Orders", table: "Orders", type: "bigint", nullable: false,
            defaultValueSql: "NEXT VALUE FOR [Orders].[OrderNumberSequence]",
            oldClrType: typeof(long), oldType: "bigint", oldNullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_Orders_OrderNumber", schema: "Orders", table: "Orders", column: "OrderNumber", unique: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(name: "IX_Orders_OrderNumber", schema: "Orders", table: "Orders");
        migrationBuilder.DropColumn(name: "OrderNumber", schema: "Orders", table: "Orders");
        migrationBuilder.DropSequence(name: "OrderNumberSequence", schema: "Orders");
    }
}
