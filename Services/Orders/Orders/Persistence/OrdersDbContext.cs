using Microsoft.EntityFrameworkCore;
using OnlineShop.Shared.Seedwork.Database;
using OnlineShop.Services.Orders.Domain.Orders;
using OnlineShop.Services.Orders.Domain.Orders.Entities;
namespace OnlineShop.Services.Orders.Persistence;
internal sealed class OrdersDbContext(DbContextOptions<OrdersDbContext> options) : EfDbContext(options), IOrdersDbContext
{
    internal DbSet<Order> Orders => Set<Order>();
    internal DbSet<OrderLine> OrderLines => Set<OrderLine>();
    protected override void OnModelCreating(ModelBuilder modelBuilder) => modelBuilder.ApplyConfigurationsFromAssembly(typeof(OrdersDbContext).Assembly);
}
