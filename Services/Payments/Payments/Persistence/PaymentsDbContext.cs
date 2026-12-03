using Microsoft.EntityFrameworkCore;
using OnlineShop.Shared.Seedwork.Database;
using OnlineShop.Services.Payments.Domain.Channels;
using OnlineShop.Services.Payments.Domain.Refunds;
using OnlineShop.Services.Payments.Domain.Transactions;
namespace OnlineShop.Services.Payments.Persistence;
public sealed class PaymentsDbContext(DbContextOptions<PaymentsDbContext> options) : EfDbContext(options), IPaymentsDbContext
{
    internal DbSet<PaymentChannel> PaymentChannels => Set<PaymentChannel>();
    internal DbSet<PaymentTransaction> PaymentTransactions => Set<PaymentTransaction>();
    internal DbSet<PaymentStartAttempt> PaymentStartAttempts => Set<PaymentStartAttempt>();
    internal DbSet<Refund> Refunds => Set<Refund>();
    internal DbSet<GatewayCallback> GatewayCallbacks => Set<GatewayCallback>();
    protected override void OnModelCreating(ModelBuilder modelBuilder) => modelBuilder.ApplyConfigurationsFromAssembly(typeof(PaymentsDbContext).Assembly);
}
