using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnlineShop.Services.Payments.Domain.Refunds;
using OnlineShop.Services.Payments.Domain.Refunds.StronglyTypeds;
using OnlineShop.Services.Payments.Domain.Transactions;
using OnlineShop.Services.Payments.Domain.Transactions.StronglyTypeds;

namespace OnlineShop.Services.Payments.Persistence.Configurations;

internal sealed class RefundConfiguration : IEntityTypeConfiguration<Refund>
{
    public void Configure(EntityTypeBuilder<Refund> builder)
    {
        builder.ToTable("Refunds", "Payments");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasConversion(x => x.Value, x => new RefundId(x)).ValueGeneratedNever();
        builder.Property(x => x.OrderId).IsRequired();
        // Read-only properties are not mapped by convention; CreatedAt drives the refund list order
        // and the reconciliation screen, so it must be a real column.
        builder.Property(x => x.CreatedAt).IsRequired();
        builder.Property(x => x.PaymentTransactionId);
        builder.Property(x => x.ReturnRequestId);
        builder.Property(x => x.RecipientId);
        builder.Property(x => x.Amount).HasPrecision(18, 2).IsRequired();
        builder.Property(x => x.Currency).HasMaxLength(3).IsRequired();
        builder.Property(x => x.Destination).HasConversion<int>().IsRequired();
        builder.Property(x => x.RequestedDestination).HasConversion<int?>();
        builder.Property(x => x.Status).HasConversion<int>().IsRequired();
        builder.Property(x => x.Reason).HasMaxLength(500).IsRequired();
        builder.Property(x => x.IdempotencyKey).HasMaxLength(128).IsRequired();
        builder.Property(x => x.Reference).HasMaxLength(200);
        builder.Property(x => x.FailureReason).HasMaxLength(500);
        // D-15: one refund per key, so a retried click can never pay twice.
        builder.HasIndex(x => x.IdempotencyKey).IsUnique();
        builder.HasIndex(x => new { x.OrderId, x.Status });
        builder.HasIndex(x => x.ReturnRequestId)
            .IsUnique()
            .HasFilter("[ReturnRequestId] IS NOT NULL");
    }
}

internal sealed class GatewayCallbackConfiguration : IEntityTypeConfiguration<GatewayCallback>
{
    public void Configure(EntityTypeBuilder<GatewayCallback> builder)
    {
        builder.ToTable("GatewayCallbacks", "Payments");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasConversion(x => x.Value, x => new GatewayCallbackId(x)).ValueGeneratedNever();
        builder.Property(x => x.Token).HasMaxLength(128).IsRequired();
        builder.Property(x => x.Status).HasMaxLength(64);
        builder.Property(x => x.Signature).HasMaxLength(200);
        builder.Property(x => x.RawBody).HasMaxLength(4000).IsRequired();
        builder.Property(x => x.Outcome).HasMaxLength(200).IsRequired();
        builder.HasIndex(x => new { x.Token, x.ReceivedAt });
    }
}
