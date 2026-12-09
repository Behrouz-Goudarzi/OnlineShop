using Microsoft.EntityFrameworkCore;
using OnlineShop.Shared.Seedwork.Database;
using OnlineShop.Services.Orders.Domain.Orders;
using OnlineShop.Services.Orders.Domain.Orders.Entities;
namespace OnlineShop.Services.Orders.Persistence;
internal sealed class OrdersDbContext(DbContextOptions<OrdersDbContext> options) : EfDbContext(options), IOrdersDbContext
{
    internal DbSet<Order> Orders => Set<Order>();
    internal DbSet<OrderLine> OrderLines => Set<OrderLine>();
    internal DbSet<OrderTimelineEntry> OrderTimeline => Set<OrderTimelineEntry>();
    internal DbSet<OrderNote> OrderNotes => Set<OrderNote>();
    public Task<string?> GetStoredCurrencyCodeAsync(Guid orderId, CancellationToken cancellationToken) =>
        Database.SqlQuery<string>($"SELECT [Currency] AS [Value] FROM [Orders].[Orders] WHERE [Id] = {orderId}")
            .SingleOrDefaultAsync(cancellationToken);
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasSequence<long>("OrderNumberSequence", "Orders").StartsAt(100001).IncrementsBy(1);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(OrdersDbContext).Assembly);
    }
}
