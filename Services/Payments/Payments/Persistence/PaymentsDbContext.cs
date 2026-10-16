using Microsoft.EntityFrameworkCore;
using OnlineShop.Shared.Seedwork.Database;
using OnlineShop.Services.Payments.Domain.Channels;
namespace OnlineShop.Services.Payments.Persistence;
public sealed class PaymentsDbContext(DbContextOptions<PaymentsDbContext> options) : EfDbContext(options), IPaymentsDbContext
{
    internal DbSet<PaymentChannel> PaymentChannels => Set<PaymentChannel>();
    protected override void OnModelCreating(ModelBuilder modelBuilder) => modelBuilder.ApplyConfigurationsFromAssembly(typeof(PaymentsDbContext).Assembly);
}
