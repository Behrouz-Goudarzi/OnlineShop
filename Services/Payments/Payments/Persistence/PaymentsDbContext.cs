using Microsoft.EntityFrameworkCore;
using OnlineShop.Shared.Seedwork.Database;
using OnlineShop.Services.Payments.Domain.Channels;
using OnlineShop.Services.Payments.Domain.Transactions;
namespace OnlineShop.Services.Payments.Persistence;
public sealed class PaymentsDbContext(DbContextOptions<PaymentsDbContext> options) : EfDbContext(options), IPaymentsDbContext
{
    internal DbSet<PaymentChannel> PaymentChannels => Set<PaymentChannel>();
    internal DbSet<PaymentTransaction> PaymentTransactions => Set<PaymentTransaction>();
    protected override void OnModelCreating(ModelBuilder modelBuilder) => modelBuilder.ApplyConfigurationsFromAssembly(typeof(PaymentsDbContext).Assembly);
}
