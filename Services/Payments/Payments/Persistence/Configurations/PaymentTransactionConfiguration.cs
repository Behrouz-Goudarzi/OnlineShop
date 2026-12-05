using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnlineShop.Services.Payments.Domain.Channels.StronglyTypeds;
using OnlineShop.Services.Payments.Domain.Transactions;
using OnlineShop.Services.Payments.Domain.Transactions.StronglyTypeds;

namespace OnlineShop.Services.Payments.Persistence.Configurations;

internal sealed class PaymentTransactionConfiguration : IEntityTypeConfiguration<PaymentTransaction>
{
    public void Configure(EntityTypeBuilder<PaymentTransaction> builder)
    {
        builder.ToTable("PaymentTransactions", "Payments");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasConversion(x => x.Value, x => new PaymentTransactionId(x)).ValueGeneratedNever();
        builder.Property(x => x.OrderId).IsRequired();
        builder.Property(x => x.ChannelId).HasConversion(x => x.Value, x => new PaymentChannelId(x)).IsRequired();
        builder.Property(x => x.Amount).HasPrecision(18, 2).IsRequired();
        builder.Property(x => x.Currency).HasMaxLength(3).IsRequired();
        builder.Property(x => x.Token).HasMaxLength(128).IsRequired();
        builder.Property(x => x.Status).HasConversion<int>().IsRequired();
        builder.Property(x => x.Reference).HasMaxLength(200);
        builder.Property(x => x.CompletedVerificationRetries).HasDefaultValue(0).IsRequired();
        builder.Property(x => x.NextVerificationAtUtc);
        builder.Property(x => x.RequiresManualVerification).HasDefaultValue(false).IsRequired();
        // Read-only properties are not mapped by convention; both are needed by the verify job and
        // by the refund ordering, so they are mapped explicitly.
        builder.Property(x => x.CreatedAt).IsRequired();
        builder.Property(x => x.SettledAt);
        builder.HasIndex(x => x.Token).IsUnique();
        builder.HasIndex(x => new { x.OrderId, x.Status });
    }
}
